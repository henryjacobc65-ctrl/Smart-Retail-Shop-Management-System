using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;
using SmartRetail.Services;

namespace SmartRetail.Controllers
{
    [Authorize]
    public class SettingsController : Controller
    {
        private readonly AppDbContext _db;
        public SettingsController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Settings"; ViewData["PageTitle"] = "Settings";
            ViewData["PageSubtitle"] = "Manage shop and account preferences";
            var uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            ViewBag.Me = await _db.Users.FindAsync(uid);
            ViewBag.Users = User.IsInRole("Admin") ? await _db.Users.OrderBy(u => u.Name).ToListAsync() : null;
            // The shop details live in the ShopSettings table (single row).
            var shop = await _db.ShopSettings.FirstOrDefaultAsync();
            if (shop == null) { shop = new SmartRetail.Models.ShopSetting(); _db.ShopSettings.Add(shop); await _db.SaveChangesAsync(); }
            return View(shop);
        }

        // Saves the Shop Information card + the Admin Profile card in one submit.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(string shopName, string shopPhone, string shopEmail, string shopAddress, string gstNumber,
                                            string name, string email)
        {
            if (string.IsNullOrWhiteSpace(shopName))
            { TempData["Error"] = "Shop name is required."; return RedirectToAction("Index"); }

            var shop = await _db.ShopSettings.FirstOrDefaultAsync();
            if (shop == null) { shop = new SmartRetail.Models.ShopSetting(); _db.ShopSettings.Add(shop); }
            shop.ShopName = shopName.Trim();
            shop.Phone = shopPhone ?? "";
            shop.Email = shopEmail ?? "";
            shop.Address = shopAddress ?? "";
            shop.GstNumber = gstNumber ?? "";

            var uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var me = await _db.Users.FindAsync(uid);
            if (me != null)
            {
                if (!string.IsNullOrWhiteSpace(name)) me.Name = name.Trim();
                // Keep the login email unique.
                if (!string.IsNullOrWhiteSpace(email) && email.Trim() != me.Email)
                {
                    if (await _db.Users.AnyAsync(u => u.Email == email.Trim() && u.UserId != uid))
                    { TempData["Error"] = "That email is already used by another user."; return RedirectToAction("Index"); }
                    me.Email = email.Trim();
                }
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = "Settings saved successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var me = await _db.Users.FindAsync(uid);
            if (me == null) return RedirectToAction("Login", "Home");
            if (!PasswordHasher.Verify(currentPassword ?? "", me.PasswordHash))
            { TempData["Error"] = "Current password is incorrect."; return RedirectToAction("Index"); }
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            { TempData["Error"] = "New password must be at least 6 characters."; return RedirectToAction("Index"); }
            if (newPassword != confirmPassword)
            { TempData["Error"] = "New passwords do not match."; return RedirectToAction("Index"); }
            me.PasswordHash = PasswordHasher.Hash(newPassword);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Password changed successfully.";
            return RedirectToAction("Index");
        }

        // Admin user management (small, on the same Settings page).
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddUser(string name, string email, string password, string role)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            { TempData["Error"] = "Name, email and password are required."; return RedirectToAction("Index"); }
            if (await _db.Users.AnyAsync(u => u.Email == email.Trim()))
            { TempData["Error"] = "This email is already registered."; return RedirectToAction("Index"); }
            _db.Users.Add(new SmartRetail.Models.User { Name = name.Trim(), Email = email.Trim(), PasswordHash = PasswordHasher.Hash(password), Role = role == "Admin" ? "Admin" : "Staff" });
            await _db.SaveChangesAsync();
            TempData["Success"] = "User added successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> SetRole(int id, string role)
        {
            // Only an Admin reaches here; nobody may demote their own account.
            var uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (id == uid) { TempData["Error"] = "You cannot change your own role."; return RedirectToAction("Index"); }
            var u = await _db.Users.FindAsync(id);
            if (u == null) { TempData["Error"] = "User not found."; return RedirectToAction("Index"); }
            u.Role = role == "Admin" ? "Admin" : "Staff";
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Role for {u.Name} updated to {u.Role}.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (id == uid) { TempData["Error"] = "You cannot delete your own account."; return RedirectToAction("Index"); }
            var u = await _db.Users.FindAsync(id);
            if (u != null) { _db.Users.Remove(u); await _db.SaveChangesAsync(); TempData["Success"] = "User deleted."; }
            return RedirectToAction("Index");
        }
    }
}
