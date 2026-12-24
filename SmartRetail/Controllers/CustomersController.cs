using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;

namespace SmartRetail.Controllers
{
    [Authorize]
    public class CustomersController : Controller
    {
        private readonly AppDbContext _db;
        public CustomersController(AppDbContext db) { _db = db; }

        // Fills the display stats the Index table expects (from real Sales).
        private async Task FillStats(List<Customer> list)
        {
            var ids = list.Select(c => c.Id).ToList();
            var agg = await _db.Sales.Where(s => s.CustomerId != null && ids.Contains(s.CustomerId.Value))
                .GroupBy(s => s.CustomerId!.Value)
                .Select(g => new { Id = g.Key, N = g.Count(), Total = g.Sum(x => x.GrandTotal), Last = g.Max(x => x.Date) })
                .ToListAsync();
            foreach (var c in list)
            {
                var a = agg.FirstOrDefault(x => x.Id == c.Id);
                c.TotalPurchases = a?.N ?? 0;
                c.TotalSpent = a?.Total ?? 0;
                c.LastPurchase = a?.Last ?? DateTime.Now;
            }
        }

        public async Task<IActionResult> Index(string search = "")
        {
            var q = _db.Customers.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(c => c.Name.Contains(search) || c.Phone.Contains(search));
            var list = await q.OrderBy(c => c.Name).ToListAsync();
            await FillStats(list);
            ViewData["Title"] = "Customers"; ViewData["PageTitle"] = "Customers";
            ViewData["PageSubtitle"] = "Manage customer relationships";
            ViewBag.Search = search;
            ViewBag.ThisMonth = await _db.Customers.CountAsync(c => c.CreatedAt.Month == DateTime.Today.Month && c.CreatedAt.Year == DateTime.Today.Year);
            ViewBag.Lifetime = await _db.Sales.SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            return View(list);
        }

        public IActionResult Create()
        {
            ViewData["Title"] = "Add Customer"; ViewData["PageTitle"] = "Add Customer";
            ViewData["PageSubtitle"] = "Add a new customer";
            return View(new Customer());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer m)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Add Customer"; ViewData["PageTitle"] = "Add Customer";
                ViewData["PageSubtitle"] = "Add a new customer";
                return View(m);
            }
            if (!string.IsNullOrWhiteSpace(m.Email) && await _db.Customers.AnyAsync(c => c.Email == m.Email))
            { ModelState.AddModelError("Email", "This email is already registered."); ViewData["Title"] = "Add Customer"; ViewData["PageTitle"] = "Add Customer"; ViewData["PageSubtitle"] = "Add a new customer"; return View(m); }
            m.CreatedAt = DateTime.Now;
            _db.Customers.Add(m);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Customer added successfully.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var c = await _db.Customers.FindAsync(id);
            if (c == null) return NotFound();
            ViewData["Title"] = "Edit Customer"; ViewData["PageTitle"] = "Edit Customer";
            ViewData["PageSubtitle"] = "Update customer details";
            return View(c);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Customer m)
        {
            var c = await _db.Customers.FindAsync(m.Id);
            if (c == null) return NotFound();
            c.Name = m.Name; c.Phone = m.Phone; c.Email = m.Email; c.Address = m.Address;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Customer updated successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var c = await _db.Customers.FindAsync(id);
            if (c == null) { TempData["Error"] = "Customer not found."; return RedirectToAction("Index"); }
            if (await _db.Sales.AnyAsync(s => s.CustomerId == id))
            { TempData["Error"] = "Cannot delete — this customer has sales history."; return RedirectToAction("Index"); }
            _db.Customers.Remove(c);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Customer deleted.";
            return RedirectToAction("Index");
        }
    }
}
