using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;

namespace SmartRetail.Controllers
{
    // Same URLs + same Razor views as before — now backed by SQL Server.
    [Authorize]
    public class ProductsController : Controller
    {
        private readonly AppDbContext _db;
        public ProductsController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index(string search = "", string category = "All", int page = 1)
        {
            const int pageSize = 8; // products per page
            var q = _db.Products.Include(p => p.Category).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));
            if (category != "All")
                q = q.Where(p => p.CategoryName == category);

            // Real pagination (the page links at the bottom really work).
            int totalCount = await q.CountAsync();
            int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages < 1) totalPages = 1;
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;

            ViewData["Title"] = "Products"; ViewData["PageTitle"] = "Products";
            ViewData["PageSubtitle"] = "Manage your store products";
            ViewBag.Search = search; ViewBag.Category = category;
            ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Page = page; ViewBag.TotalPages = totalPages; ViewBag.TotalCount = totalCount;
            return View(await q.OrderBy(p => p.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var p = await _db.Products.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return NotFound();
            ViewData["Title"] = p.Name; ViewData["PageTitle"] = p.Name;
            ViewData["PageSubtitle"] = "Product details";
            return View(p);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Add Product"; ViewData["PageTitle"] = "Add Product";
            ViewData["PageSubtitle"] = "Add a new product to inventory";
            ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Suppliers = await _db.Suppliers.OrderBy(s => s.Name).ToListAsync();
            return View(new Product());
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Product m)
        {
            ViewData["Title"] = "Add Product"; ViewData["PageTitle"] = "Add Product";
            ViewData["PageSubtitle"] = "Add a new product to inventory";
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
                ViewBag.Suppliers = await _db.Suppliers.OrderBy(s => s.Name).ToListAsync();
                return View(m);
            }
            if (await _db.Products.AnyAsync(p => p.Sku == m.Sku)) // duplicate SKU
                ModelState.AddModelError("Sku", "This SKU already exists.");
            var cat = await _db.Categories.FindAsync(m.CategoryId);
            if (cat == null) ModelState.AddModelError("CategoryId", "Please select a category.");
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
                ViewBag.Suppliers = await _db.Suppliers.OrderBy(s => s.Name).ToListAsync();
                return View(m);
            }
            m.CategoryName = cat!.Name; m.Icon = cat.Icon; m.Color = cat.Color;

            if (m.SupplierId.HasValue)
            {
                var sup = await _db.Suppliers.FindAsync(m.SupplierId);
                m.Supplier = sup?.Name ?? "";
            }
            m.LastUpdated = DateTime.Now; m.CreatedAt = DateTime.Now;
            _db.Products.Add(m);
            await _db.SaveChangesAsync();
            _db.StockTransactions.Add(new StockTransaction { ProductId = m.Id, TransactionType = "IN", Quantity = m.Stock, Reference = "Opening stock" });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Product added successfully.";
            return RedirectToAction("Index");
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var p = await _db.Products.FindAsync(id);
            if (p == null) return NotFound();
            ViewData["Title"] = "Edit Product"; ViewData["PageTitle"] = "Edit Product";
            ViewData["PageSubtitle"] = "Update product information";
            ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Suppliers = await _db.Suppliers.OrderBy(s => s.Name).ToListAsync();
            return View(p);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Product m)
        {
            var p = await _db.Products.FindAsync(m.Id);
            if (p == null) return NotFound();
            if (await _db.Products.AnyAsync(x => x.Id != m.Id && x.Sku == m.Sku))
            {
                ModelState.AddModelError("Sku", "This SKU already exists.");
                ViewBag.Categories = await _db.Categories.ToListAsync(); ViewBag.Suppliers = await _db.Suppliers.ToListAsync();
                ViewData["Title"] = "Edit Product"; ViewData["PageTitle"] = "Edit Product"; ViewData["PageSubtitle"] = "Update product information";
                return View(m);
            }
            var cat = await _db.Categories.FindAsync(m.CategoryId);
            p.Name = m.Name; p.Sku = m.Sku; p.CategoryId = m.CategoryId;
            p.CategoryName = cat?.Name ?? p.CategoryName;
            if (cat != null) { p.Icon = cat.Icon; p.Color = cat.Color; }
            p.Description = m.Description; p.SupplierId = m.SupplierId;
            p.Supplier = m.SupplierId.HasValue ? (await _db.Suppliers.FindAsync(m.SupplierId))?.Name ?? m.Supplier : m.Supplier;
            p.PurchasePrice = m.PurchasePrice; p.SellingPrice = m.SellingPrice;
            p.Stock = m.Stock; p.MinStock = m.MinStock; p.LastUpdated = DateTime.Now;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Product updated successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _db.Products.FindAsync(id);
            if (p == null) { TempData["Error"] = "Product not found."; return RedirectToAction("Index"); }
            if (await _db.SaleItems.AnyAsync(i => i.ProductId == id)) // keep sales history
            {
                TempData["Error"] = "Cannot delete this product — it has sales history. Set stock to 0 instead.";
                return RedirectToAction("Index");
            }
            _db.Products.Remove(p);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Product deleted successfully.";
            return RedirectToAction("Index");
        }
    }
}