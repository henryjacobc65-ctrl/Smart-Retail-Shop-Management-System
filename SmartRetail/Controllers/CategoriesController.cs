using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;

namespace SmartRetail.Controllers
{
    [Authorize]
    public class CategoriesController : Controller
    {
        private readonly AppDbContext _db;
        public CategoriesController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index(string search = "")
        {
            var q = _db.Categories.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(c => c.Name.Contains(search));
            var list = await q.OrderBy(c => c.Name).ToListAsync();
            // Live product counts for the cards.
            var counts = await _db.Products.GroupBy(p => p.CategoryId)
                .Select(g => new { g.Key, N = g.Count() }).ToListAsync();
            foreach (var c in list)
                c.ProductCount = counts.FirstOrDefault(x => x.Key == c.Id)?.N ?? 0;
            ViewData["Title"] = "Categories"; ViewData["PageTitle"] = "Categories";
            ViewData["PageSubtitle"] = "Organise products into categories";
            ViewBag.Search = search;
            return View(list);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(string name, string description)
        {
            if (string.IsNullOrWhiteSpace(name)) { TempData["Error"] = "Category name is required."; return RedirectToAction("Index"); }
            if (await _db.Categories.AnyAsync(c => c.Name == name.Trim()))
            { TempData["Error"] = "A category with this name already exists."; return RedirectToAction("Index"); }
            _db.Categories.Add(new Category { Name = name.Trim(), Description = description ?? "", Icon = "fa-tag", Color = "#0F5257" });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Category added successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, string name, string description)
        {
            var c = await _db.Categories.FindAsync(id);
            if (c == null) { TempData["Error"] = "Category not found."; return RedirectToAction("Index"); }
            if (await _db.Categories.AnyAsync(x => x.Id != id && x.Name == name.Trim()))
            { TempData["Error"] = "A category with this name already exists."; return RedirectToAction("Index"); }
            c.Name = name.Trim(); c.Description = description ?? "";
            // Keep product display names in sync.
            foreach (var p in await _db.Products.Where(p => p.CategoryId == id).ToListAsync())
                p.CategoryName = c.Name;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Category updated.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var c = await _db.Categories.FindAsync(id);
            if (c == null) { TempData["Error"] = "Category not found."; return RedirectToAction("Index"); }
            if (await _db.Products.AnyAsync(p => p.CategoryId == id))
            { TempData["Error"] = "Cannot delete — products exist in this category. Move them first."; return RedirectToAction("Index"); }
            _db.Categories.Remove(c);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Category deleted.";
            return RedirectToAction("Index");
        }
    }
}
