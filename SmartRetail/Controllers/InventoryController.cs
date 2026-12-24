using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;

namespace SmartRetail.Controllers
{
    [Authorize]
    public class InventoryController : Controller
    {
        private readonly AppDbContext _db;
        public InventoryController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index(string search = "", string status = "All")
        {
            var q = _db.Products.Include(p => p.Category).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(p => p.Name.Contains(search));
            if (status == "In Stock") q = q.Where(p => p.Stock > p.MinStock);
            else if (status == "Low Stock") q = q.Where(p => p.Stock > 0 && p.Stock <= p.MinStock);
            else if (status == "Out of Stock") q = q.Where(p => p.Stock <= 0);
            ViewData["Title"] = "Inventory"; ViewData["PageTitle"] = "Inventory";
            ViewData["PageSubtitle"] = "Monitor stock levels";
            ViewBag.Search = search; ViewBag.Status = status;
            ViewBag.TotalUnits = await _db.Products.SumAsync(p => (int?)p.Stock) ?? 0;
            ViewBag.Low = await _db.Products.CountAsync(p => p.Stock > 0 && p.Stock <= p.MinStock);
            ViewBag.Out = await _db.Products.CountAsync(p => p.Stock <= 0);
            ViewBag.Value = await _db.Products.SumAsync(p => (decimal?)(p.Stock * p.PurchasePrice)) ?? 0;
            ViewBag.History = await _db.StockTransactions.Include(t => t.Product)
                .OrderByDescending(t => t.Date).Take(20).ToListAsync();
            return View(await q.OrderBy(p => p.Name).ToListAsync());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Restock(int id, int qty)
        {
            var p = await _db.Products.FindAsync(id);
            if (p == null) { TempData["Error"] = "Product not found."; return RedirectToAction("Index"); }
            if (qty <= 0) { TempData["Error"] = "Quantity must be positive."; return RedirectToAction("Index"); }
            p.Stock += qty; p.LastUpdated = DateTime.Now;
            _db.StockTransactions.Add(new SmartRetail.Models.StockTransaction { ProductId = id, TransactionType = "IN", Quantity = qty, Reference = "Manual restock" });
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{p.Name} restocked (+{qty}).";
            return RedirectToAction("Index");
        }
    }
}
