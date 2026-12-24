using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SmartRetail.Data;

// Beginner-friendly startup: services at top, pipeline below.
var builder = WebApplication.CreateBuilder(args);

// SQL Server via EF Core. Connection string lives in appsettings.json
// ("ConnectionStrings:DefaultConnection") — never hard-coded here.
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllersWithViews();

// Cookie auth (simplest for MVC + viva). Admin/Staff roles via [Authorize(Roles=...)].
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Home/Login";
        o.AccessDeniedPath = "/Home/Login";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Auto-create/update DB + seed demo data on startup (college-friendly: no manual SQL).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    try
    {
        db.Database.Migrate();   // applies EF migrations (creates tables on first run)
        DbSeeder.Seed(db);       // inserts admin/staff/products/... only if empty
    }
    catch (Exception ex)
    {
        // Friendly message, no connection string / stack trace leaked to users.
        log.LogError(ex, "Database initialisation failed. Check ConnectionStrings:DefaultConnection in appsettings.json.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
