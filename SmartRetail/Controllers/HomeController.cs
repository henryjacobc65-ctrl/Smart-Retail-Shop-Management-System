using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Models;
using SmartRetail.Services;

namespace SmartRetail.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        public HomeController(AppDbContext db) { _db = db; }

        [Authorize]
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            // All numbers below come straight from SQL Server (no hard-coded values).
            var vm = new DashboardViewModel
            {
                TotalProducts = await _db.Products.CountAsync(),
                TotalCustomers = await _db.Customers.CountAsync(),
                TotalSuppliers = await _db.Suppliers.CountAsync(),
                TodaySales = await _db.Sales.Where(s => s.Date.Date == today).SumAsync(s => (decimal?)s.GrandTotal) ?? 0,
                YesterdaySales = await _db.Sales.Where(s => s.Date.Date == today.AddDays(-1)).SumAsync(s => (decimal?)s.GrandTotal) ?? 0,
                MonthSales = await _db.Sales.Where(s => s.Date >= monthStart).SumAsync(s => (decimal?)s.GrandTotal) ?? 0,
                TotalSales = await _db.Sales.SumAsync(s => (decimal?)s.GrandTotal) ?? 0,
                LowStockCount = await _db.Products.CountAsync(p => p.Stock <= p.MinStock),
                NewProductsThisMonth = await _db.Products.CountAsync(p => p.CreatedAt >= monthStart),
                NewCustomersThisMonth = await _db.Customers.CountAsync(c => c.CreatedAt >= monthStart),
                PendingSaleCount = await _db.Sales.CountAsync(s => s.Status == "Pending"),
                RecentSales = await _db.Sales.OrderByDescending(s => s.Date).Take(6).ToListAsync(),
                LowStockProducts = await _db.Products.Where(p => p.Stock <= p.MinStock)
                                     .OrderBy(p => p.Stock).Take(5).ToListAsync()
            };
            ViewData["Title"] = "Dashboard"; ViewData["PageTitle"] = "Dashboard";
            ViewData["PageSubtitle"] = "Welcome back - here is what is happening today.";
            return View(vm);
        }

        [AllowAnonymous]
        public IActionResult Login() 
        { 
            return View();
        }

        // Real DB login with hashed passwords (no plain text anywhere).
        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Please enter email and password.";
                return View();
            }
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email.Trim());
            if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
            {
                TempData["Error"] = "Invalid email or password."; // same message either way (no user enumeration)
                return View();
            }
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.Name),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role),
            };
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
            TempData["Success"] = $"Welcome back, {user.Name}!";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "You have been logged out.";
            return RedirectToAction("Login");
        }

        public IActionResult Error() => View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
    }
}
