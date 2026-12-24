using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;

namespace SmartRetail.Controllers
{
    [Authorize]
    public class SuppliersController : Controller
    {
        private readonly AppDbContext _db;
        public SuppliersController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index(string search = "")
        {
            var q = _db.Suppliers.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(s => s.Name.Contains(search) || s.Phone.Contains(search));
            ViewData["Title"] = "Suppliers"; ViewData["PageTitle"] = "Suppliers";
            ViewData["PageSubtitle"] = "Manage product suppliers";
            ViewBag.Search = search;
            return View(await q.OrderBy(s => s.Name).ToListAsync());
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            ViewData["Title"] = "Add Supplier"; ViewData["PageTitle"] = "Add Supplier";
            ViewData["PageSubtitle"] = "Add a new supplier";
            return View(new Supplier());
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Supplier m)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Add Supplier"; ViewData["PageTitle"] = "Add Supplier";
                ViewData["PageSubtitle"] = "Add a new supplier";
                return View(m);
            }
            _db.Suppliers.Add(m);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Supplier added successfully.";
            return RedirectToAction("Index");
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var s = await _db.Suppliers.FindAsync(id);
            if (s == null) return NotFound();
            ViewData["Title"] = "Edit Supplier"; ViewData["PageTitle"] = "Edit Supplier";
            ViewData["PageSubtitle"] = "Update supplier details";
            return View(s);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Supplier m)
        {
            var s = await _db.Suppliers.FindAsync(m.Id);
            if (s == null) return NotFound();
            s.Name = m.Name; s.Phone = m.Phone; s.Email = m.Email; s.Address = m.Address;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Supplier updated successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var s = await _db.Suppliers.FindAsync(id);
            if (s == null) { TempData["Error"] = "Supplier not found."; return RedirectToAction("Index"); }
            if (await _db.Purchases.AnyAsync(p => p.SupplierId == id))
            { TempData["Error"] = "Cannot delete — purchase history exists for this supplier."; return RedirectToAction("Index"); }
            // Unlink products (keep products, clear supplier FK).
            foreach (var p in await _db.Products.Where(p => p.SupplierId == id).ToListAsync())
                p.SupplierId = null;
            _db.Suppliers.Remove(s);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Supplier deleted.";
            return RedirectToAction("Index");
        }
    }
}
