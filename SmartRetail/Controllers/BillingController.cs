using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;

namespace SmartRetail.Controllers
{
    // POS screen — same view as before; CompleteSale now writes to SQL Server.
    [Authorize]
    public class BillingController : Controller
    {
        private readonly AppDbContext _db;
        public BillingController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Billing / POS"; ViewData["PageTitle"] = "Billing / POS";
            ViewData["PageSubtitle"] = "Create a new sale";
            ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Customers = await _db.Customers.OrderBy(c => c.Name).ToListAsync();
            return View(await _db.Products.OrderBy(p => p.Name).ToListAsync());
        }

        // Called by billing.js with the cart. ALL totals are re-computed here
        // from DB prices — frontend numbers are never trusted.
        [HttpPost]
        public async Task<IActionResult> CompleteSale([FromBody] CompleteSaleRequest req)
        {
            try
            {
                if (req == null || req.Items == null || req.Items.Count == 0)
                    return Json(new { success = false, message = "Cart is empty." });
                if (req.PaymentMethod != "Cash" && req.PaymentMethod != "UPI" && req.PaymentMethod != "Card")
                    return Json(new { success = false, message = "Invalid payment method." });

                var productIds = req.Items.Select(i => i.ProductId).Distinct().ToList();
                var dbProducts = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();
                if (dbProducts.Count != productIds.Count)
                    return Json(new { success = false, message = "One or more products no longer exist." });

                // Backend validation: qty > 0 and enough stock for every line.
                foreach (var line in req.Items)
                {
                    if (line.Qty <= 0)
                        return Json(new { success = false, message = "Quantity must be positive." });
                    var p = dbProducts.First(x => x.Id == line.ProductId);
                    if (p.Stock < line.Qty)
                        return Json(new { success = false, message = $"Not enough stock for {p.Name} (only {p.Stock} left)." });
                }

                // Backend totals from DB prices (ignore client-side amounts).
                decimal sub = req.Items.Sum(line =>
                    dbProducts.First(p => p.Id == line.ProductId).SellingPrice * line.Qty);
                decimal discPct = Math.Clamp(req.DiscountPct, 0, 50);
                decimal disc = Math.Round(sub * discPct / 100, 2);
                decimal tax = Math.Round((sub - disc) * 0.05m, 2); // 5% GST like the UI
                decimal grand = sub - disc + tax;

                int? custId = null; string custName = "Walk-in";
                if (req.CustomerId.HasValue)
                {
                    var c = await _db.Customers.FindAsync(req.CustomerId);
                    if (c != null) { custId = c.Id; custName = c.Name; }
                }
                else if (!string.IsNullOrWhiteSpace(req.CustomerName))
                {
                    custName = req.CustomerName.Trim();
                    var existing = await _db.Customers.FirstOrDefaultAsync(c => c.Name == custName);
                    if (existing != null) custId = existing.Id;
                }

                int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId);

                // Invoice number: INV-<year>-<running number>. We check the database so
                // the same number can never be issued twice (even after deletions).
                string prefix = "INV-" + DateTime.Now.ToString("yyyy") + "-";
                int nextNo = (await _db.Sales.CountAsync(s => s.InvoiceNo.StartsWith(prefix))) + 1;
                string invoiceNo = prefix + nextNo.ToString("D3");
                while (await _db.Sales.AnyAsync(s => s.InvoiceNo == invoiceNo))
                {
                    nextNo++;
                    invoiceNo = prefix + nextNo.ToString("D3");
                }

                var sale = new Sale
                {
                    InvoiceNo = invoiceNo,
                    CustomerId = custId, CustomerName = custName,
                    UserId = userId == 0 ? null : userId,
                    Date = DateTime.Now, PaymentMethod = req.PaymentMethod, Status = "Completed",
                    SubTotal = sub, Discount = disc, Tax = tax, GrandTotal = grand
                };
                foreach (var line in req.Items)
                {
                    var p = dbProducts.First(x => x.Id == line.ProductId);
                    sale.Items.Add(new SaleItem { ProductId = p.Id, ProductName = p.Name, Qty = line.Qty, Price = p.SellingPrice });
                    p.Stock -= line.Qty; // auto decrease stock
                    p.LastUpdated = DateTime.Now;
                    _db.StockTransactions.Add(new StockTransaction { ProductId = p.Id, TransactionType = "OUT", Quantity = line.Qty, Reference = sale.InvoiceNo, Date = DateTime.Now });
                }
                _db.Sales.Add(sale);
                await _db.SaveChangesAsync();
                return Json(new { success = true, invoice = sale.InvoiceNo, total = grand });
            }
            catch (Exception)
            {
                // Never leak SQL/stack details to the browser.
                return Json(new { success = false, message = "Unable to complete the sale. Please try again." });
            }
        }

        public class CartLine
        {
            public int ProductId { get; set; }
            public int Qty { get; set; }
        }
        public class CompleteSaleRequest
        {
            public int? CustomerId { get; set; }
            public string CustomerName { get; set; } = "";
            public string PaymentMethod { get; set; } = "Cash";
            public decimal DiscountPct { get; set; }
            public List<CartLine> Items { get; set; } = new();
        }
    }
}
