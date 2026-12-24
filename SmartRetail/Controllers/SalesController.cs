using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;

namespace SmartRetail.Controllers
{
    [Authorize]
    public class SalesController : Controller
    {
        private readonly AppDbContext _db;
        public SalesController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index(string search = "", string payment = "All", string status = "All")
        {
            var q = _db.Sales.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(s => s.InvoiceNo.Contains(search) || s.CustomerName.Contains(search));
            if (payment != "All") q = q.Where(s => s.PaymentMethod == payment);
            if (status != "All") q = q.Where(s => s.Status == status);
            ViewData["Title"] = "Sales"; ViewData["PageTitle"] = "Sales";
            ViewData["PageSubtitle"] = "Track all sales transactions";
            ViewBag.Search = search; ViewBag.Payment = payment; ViewBag.Status = status;
            ViewBag.Total = await _db.Sales.SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            ViewBag.Today = await _db.Sales.Where(s => s.Date.Date == DateTime.Today).SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            ViewBag.Pending = await _db.Sales.Where(s => s.Status == "Pending").SumAsync(s => (decimal?)s.GrandTotal) ?? 0;
            ViewBag.Count = await _db.Sales.CountAsync();
            return View(await q.OrderByDescending(s => s.Date).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var s = await _db.Sales.Include(x => x.Items).ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound();
            ViewData["Title"] = s.InvoiceNo; ViewData["PageTitle"] = s.InvoiceNo;
            ViewData["PageSubtitle"] = "Sale details";
            return View(s);
        }
    }
}
