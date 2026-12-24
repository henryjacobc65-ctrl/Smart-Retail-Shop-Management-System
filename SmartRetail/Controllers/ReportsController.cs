using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;

namespace SmartRetail.Controllers
{
    /// <summary>
    /// Reports page. Every figure is calculated from SQL Server with real
    /// GROUP BY / SUM queries - nothing on this page is hard-coded.
    /// </summary>
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly AppDbContext _db;
        public ReportsController(AppDbContext db) { _db = db; }

        // ---------- Reports page ----------
        public async Task<IActionResult> Index(DateTime? from, DateTime? to)
        {
            ViewData["Title"] = "Reports"; ViewData["PageTitle"] = "Reports & Analytics";
            ViewData["PageSubtitle"] = "Sales performance and insights";
            return View(await BuildReport(from, to));
        }

        // ---------- CSV export of the filtered sales rows ----------
        public async Task<IActionResult> ExportCsv(DateTime? from, DateTime? to)
        {
            var q = _db.Sales.AsQueryable();
            if (from.HasValue) q = q.Where(s => s.Date >= from.Value);
            if (to.HasValue) q = q.Where(s => s.Date <= to.Value.AddDays(1));
            var rows = await q.OrderBy(s => s.Date).ToListAsync();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("InvoiceNo,Date,Customer,Payment,Status,SubTotal,Discount,Tax,GrandTotal");
            foreach (var s in rows)
                sb.AppendLine($"{s.InvoiceNo},{s.Date:dd-MM-yyyy HH:mm},{s.CustomerName},{s.PaymentMethod},{s.Status},{s.SubTotal},{s.Discount},{s.Tax},{s.GrandTotal}");

            // A CSV file download - Excel opens it directly.
            var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", $"smart-retail-sales-{DateTime.Now:yyyyMMdd-HHmm}.csv");
        }

        // ---------- Builds the whole report model from the database ----------
        private async Task<ReportsViewModel> BuildReport(DateTime? from, DateTime? to)
        {
            var vm = new ReportsViewModel { From = from, To = to };
            var q = _db.Sales.AsQueryable();
            if (from.HasValue) q = q.Where(s => s.Date >= from.Value);
            if (to.HasValue) q = q.Where(s => s.Date <= to.Value.AddDays(1));

            // ---- KPI cards ----
            vm.Revenue = await q.SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            vm.Orders = await q.CountAsync();
            vm.AvgOrder = vm.Orders == 0 ? 0 : Math.Round(vm.Revenue / vm.Orders, 2);

            // Growth = this calendar month compared with last calendar month.
            var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);
            decimal cur = await _db.Sales.Where(s => s.Date >= thisMonth).SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            decimal prev = await _db.Sales.Where(s => s.Date >= lastMonth && s.Date < thisMonth).SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            vm.GrowthPct = prev == 0 ? (cur > 0 ? 100 : 0) : Math.Round((cur - prev) / prev * 100, 1);

            // ---- Daily sales (last 7 days) ----
            var dayTotals = await _db.Sales.Where(s => s.Date >= DateTime.Today.AddDays(-6))
                .GroupBy(s => s.Date.Date)
                .Select(g => new { Day = g.Key, Total = g.Sum(x => x.GrandTotal) }).ToListAsync();
            for (int i = 6; i >= 0; i--)
            {
                var day = DateTime.Today.AddDays(-i);
                vm.DailySales.Add(new ChartPoint
                {
                    Label = day.ToString("ddd"),
                    Value = dayTotals.FirstOrDefault(x => x.Day == day)?.Total ?? 0
                });
            }

            // ---- Monthly sales (last 6 months) ----
            for (int i = 5; i >= 0; i--)
            {
                var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-i);
                var end = start.AddMonths(1);
                vm.MonthlySales.Add(new ChartPoint
                {
                    Label = start.ToString("MMM"),
                    Value = await _db.Sales.Where(s => s.Date >= start && s.Date < end).SumAsync(s => (decimal?)s.GrandTotal) ?? 0
                });
            }

            // ---- Sales by category (donut chart) ----
            // Multiplies price x qty per sale line, then groups the products by category.
            var catRows = await _db.SaleItems
                .Join(_db.Products, si => si.ProductId, p => p.Id, (si, p) => new { si.Qty, si.Price, p.CategoryName })
                .GroupBy(x => x.CategoryName)
                .Select(g => new { Category = g.Key, Total = g.Sum(x => x.Qty * x.Price) })
                .OrderByDescending(x => x.Total).ToListAsync();
            foreach (var r in catRows)
                vm.CategoryShare.Add(new ChartPoint { Label = r.Category ?? "Other", Value = r.Total });

            // ---- Top selling products ----
            var topRows = await _db.SaleItems
                .Join(_db.Products, si => si.ProductId, p => p.Id,
                      (si, p) => new { si.Qty, si.Price, p.Name, p.CategoryName, p.Icon, p.Color })
                .GroupBy(x => new { x.Name, x.CategoryName, x.Icon, x.Color })
                .Select(g => new
                {
                    g.Key.Name, g.Key.CategoryName, g.Key.Icon, g.Key.Color,
                    Qty = g.Sum(x => x.Qty),
                    Revenue = g.Sum(x => x.Qty * x.Price)
                })
                .OrderByDescending(x => x.Qty).Take(5).ToListAsync();
            foreach (var r in topRows)
                vm.TopProducts.Add(new TopProductRow
                {
                    Name = r.Name ?? "", CategoryName = r.CategoryName ?? "",
                    Icon = string.IsNullOrEmpty(r.Icon) ? "fa-box" : r.Icon,
                    Color = string.IsNullOrEmpty(r.Color) ? "#0F5257" : r.Color,
                    Qty = r.Qty, Revenue = r.Revenue
                });

            // ---- Stock report ----
            vm.TotalUnits = await _db.Products.SumAsync(p => (int?)p.Stock) ?? 0;
            vm.StockValue = await _db.Products.SumAsync(p => (decimal?)(p.Stock * p.PurchasePrice)) ?? 0;
            vm.LowStockCount = await _db.Products.CountAsync(p => p.Stock > 0 && p.Stock <= p.MinStock);
            vm.OutOfStockCount = await _db.Products.CountAsync(p => p.Stock == 0);

            // ---- Purchase report ----
            vm.PurchaseCount = await _db.Purchases.CountAsync();
            vm.PurchaseTotal = await _db.Purchases.SumAsync(p => (decimal?)p.TotalAmount) ?? 0;
            vm.RecentPurchases = await _db.Purchases.OrderByDescending(p => p.Date).Take(5).ToListAsync();

            // ---- Revenue summary numbers ----
            vm.WeekSales = await _db.Sales.Where(s => s.Date >= DateTime.Today.AddDays(-6)).SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            vm.MonthSales = cur;
            int activeDays = await _db.Sales.Select(s => s.Date.Date).Distinct().CountAsync();
            decimal allTime = await _db.Sales.SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            vm.AvgDailySales = activeDays == 0 ? 0 : Math.Round(allTime / activeDays, 0);
            var best = vm.DailySales.OrderByDescending(x => x.Value).FirstOrDefault();
            vm.BestDay = (best != null && best.Value > 0) ? best.Label : "-";

            return vm;
        }
    }
}
