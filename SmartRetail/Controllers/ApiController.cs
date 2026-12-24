using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;

namespace SmartRetail.Controllers
{
    // JSON APIs for charts + POS customer dropdown (all require login).
    // NOTE: the route is "api" (not "api/[controller]") because the class is named
    // ApiController — using the token would produce /api/Api/... and break the
    // JavaScript fetch calls in dashboard.js.
    [Authorize]
    [Route("api")]
    [ApiController]
    public class ApiController : ControllerBase
    {
        private readonly AppDbContext _db;
        public ApiController(AppDbContext db) { _db = db; }

        // Last 7 days revenue, plus the same 7 days a week earlier for comparison.
        [HttpGet("weekly-sales")]
        public async Task<IActionResult> WeeklySales()
        {
            var labels = new List<string>();
            var current = new List<decimal>();
            var previous = new List<decimal>();
            for (int i = 6; i >= 0; i--)
            {
                var day = DateTime.Today.AddDays(-i);
                labels.Add(day.ToString("ddd"));
                current.Add(await _db.Sales.Where(s => s.Date.Date == day).SumAsync(s => (decimal?)s.GrandTotal) ?? 0);
                var prevDay = day.AddDays(-7);
                previous.Add(await _db.Sales.Where(s => s.Date.Date == prevDay).SumAsync(s => (decimal?)s.GrandTotal) ?? 0);
            }
            return Ok(new { labels, current, previous });
        }

        // Revenue per category for the dashboard donut.
        [HttpGet("category-sales")]
        public async Task<IActionResult> CategorySales()
        {
            var rows = await (from i in _db.SaleItems
                              join p in _db.Products on i.ProductId equals p.Id
                              group i by p.CategoryName into g
                              select new { name = g.Key, revenue = g.Sum(x => x.Qty * x.Price) })
                              .OrderByDescending(r => r.revenue).Take(6).ToListAsync();
            return Ok(rows);
        }

        // Live product search for POS (prevents selling deleted items).
        [HttpGet("products")]
        public async Task<IActionResult> Products(string q = "")
        {
            var list = await _db.Products
                .Where(p => string.IsNullOrEmpty(q) || p.Name.Contains(q) || p.Sku.Contains(q))
                .OrderBy(p => p.Name).Take(50)
                .Select(p => new { p.Id, p.Name, p.Sku, p.CategoryName, p.SellingPrice, p.Stock, p.MinStock })
                .ToListAsync();
            return Ok(list);
        }

        // Most recent bills (used by the dashboard "Recent Sales" refresh button).
        [HttpGet("recent-sales")]
        public async Task<IActionResult> RecentSales(int take = 6)
        {
            var rows = await _db.Sales.OrderByDescending(s => s.Date).Take(take)
                .Select(s => new
                {
                    s.InvoiceNo, s.CustomerName, date = s.Date.ToString("dd MMM, hh:mm tt"),
                    amount = s.GrandTotal, s.PaymentMethod, s.Status
                }).ToListAsync();
            return Ok(rows);
        }

        // Current low-stock list (used by the dashboard restock panel).
        [HttpGet("low-stock")]
        public async Task<IActionResult> LowStock()
        {
            var rows = await _db.Products.Where(p => p.Stock <= p.MinStock)
                .OrderBy(p => p.Stock)
                .Select(p => new { p.Id, p.Name, p.Stock, p.MinStock, p.CategoryName })
                .ToListAsync();
            return Ok(rows);
        }

        // Customer list for the POS dropdown.
        [HttpGet("customers")]
        public async Task<IActionResult> Customers()
        {
            var rows = await _db.Customers.OrderBy(c => c.Name)
                .Select(c => new { c.Id, c.Name, c.Phone }).ToListAsync();
            return Ok(rows);
        }
    }
}
