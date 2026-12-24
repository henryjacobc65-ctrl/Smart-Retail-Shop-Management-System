using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;

namespace SmartRetail.Controllers
{
    [Authorize]
    public class PurchasesController : Controller
    {
        private readonly AppDbContext _db;
        public PurchasesController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Purchases"; ViewData["PageTitle"] = "Purchases";
            ViewData["PageSubtitle"] = "Stock purchases from suppliers";
            var list = await _db.Purchases.Include(p => p.Supplier)
                .OrderByDescending(p => p.Date).ToListAsync();
            ViewBag.Total = list.Sum(p => p.TotalAmount);
            return View(list);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "New Purchase"; ViewData["PageTitle"] = "New Purchase";
            ViewData["PageSubtitle"] = "Add stock from a supplier";
            ViewBag.Suppliers = await _db.Suppliers.OrderBy(s => s.Name).ToListAsync();
            ViewBag.Products = await _db.Products.OrderBy(p => p.Name).ToListAsync();
            return View();
        }

        // Lines posted as parallel arrays from the form (simplest for viva).
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(int? supplierId, List<int> productIds, List<int> quantities, List<decimal> costs)
        {
            ViewData["Title"] = "New Purchase"; ViewData["PageTitle"] = "New Purchase";
            ViewData["PageSubtitle"] = "Add stock from a supplier";
            if (productIds == null || productIds.Count == 0)
            {
                TempData["Error"] = "Please add at least one product.";
                ViewBag.Suppliers = await _db.Suppliers.OrderBy(s => s.Name).ToListAsync();
                ViewBag.Products = await _db.Products.OrderBy(p => p.Name).ToListAsync();
                return View();
            }
            var dbProducts = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();
            var purchase = new Purchase { SupplierId = supplierId, Date = DateTime.Now };
            if (supplierId.HasValue)
                purchase.SupplierName = (await _db.Suppliers.FindAsync(supplierId))?.Name ?? "";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int uid);
            purchase.UserId = uid == 0 ? null : uid;
            decimal total = 0;
            for (int i = 0; i < productIds.Count; i++)
            {
                int qty = i < quantities.Count ? quantities[i] : 0;
                decimal cost = i < costs.Count ? costs[i] : 0;
                if (qty <= 0 || cost < 0) continue; // skip bad rows
                var p = dbProducts.FirstOrDefault(x => x.Id == productIds[i]);
                if (p == null) continue;
                purchase.Items.Add(new PurchaseItem { ProductId = p.Id, ProductName = p.Name, Quantity = qty, UnitCost = cost });
                total += qty * cost;
                p.Stock += qty; // auto increase stock
                p.PurchasePrice = cost; // keep latest cost
                p.LastUpdated = DateTime.Now;
                _db.StockTransactions.Add(new StockTransaction { ProductId = p.Id, TransactionType = "IN", Quantity = qty, Reference = "Purchase", Date = DateTime.Now });
            }
            if (purchase.Items.Count == 0)
            {
                TempData["Error"] = "No valid purchase lines. Quantity must be positive.";
                ViewBag.Suppliers = await _db.Suppliers.OrderBy(s => s.Name).ToListAsync();
                ViewBag.Products = await _db.Products.OrderBy(p => p.Name).ToListAsync();
                return View();
            }
            purchase.TotalAmount = total;
            _db.Purchases.Add(purchase);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Purchase saved (Rs{total:N0}). Stock updated.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Details(int id)
        {
            var p = await _db.Purchases.Include(x => x.Items).Include(x => x.Supplier).FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return NotFound();
            ViewData["Title"] = "Purchase #" + p.Id; ViewData["PageTitle"] = "Purchase #" + p.Id;
            ViewData["PageSubtitle"] = "Purchase details";
            return View(p);
        }
    }
}
