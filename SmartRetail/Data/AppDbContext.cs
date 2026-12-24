using Microsoft.EntityFrameworkCore;
using SmartRetail.Models;

namespace SmartRetail.Data
{
    /// <summary>
    /// EF Core database context. Beginner-friendly:
    /// one DbSet per table, relationships in OnModelCreating.
    /// Connection string comes from appsettings.json (never hard-coded).
    /// </summary>
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Sale> Sales => Set<Sale>();
        public DbSet<SaleItem> SaleItems => Set<SaleItem>();
        public DbSet<Purchase> Purchases => Set<Purchase>();
        public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();
        public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();
        public DbSet<ShopSetting> ShopSettings => Set<ShopSetting>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            // --- Unique constraints (duplicate prevention) ---
            b.Entity<User>().HasIndex(u => u.Email).IsUnique();
            b.Entity<Category>().HasIndex(c => c.Name).IsUnique();
            b.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
            b.Entity<Sale>().HasIndex(s => s.InvoiceNo).IsUnique();

            // --- Product relations ---
            b.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict); // cannot delete category with products

            b.Entity<Product>()
                .HasOne(p => p.SupplierRef)
                .WithMany(s => s.Products)
                .HasForeignKey(p => p.SupplierId)
                .OnDelete(DeleteBehavior.SetNull);

            // Column names match the requested schema while property names
            // stay identical to the existing Razor views.
            b.Entity<Product>().Property(p => p.Stock).HasColumnName("StockQuantity");
            b.Entity<Product>().Property(p => p.MinStock).HasColumnName("ReorderLevel");

            // --- Sale relations ---
            b.Entity<Sale>()
                .HasOne(s => s.Customer)
                .WithMany(c => c.Sales)
                .HasForeignKey(s => s.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            b.Entity<Sale>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            b.Entity<SaleItem>()
                .HasOne(i => i.Sale)
                .WithMany(s => s.Items)
                .HasForeignKey(i => i.SaleId)
                .OnDelete(DeleteBehavior.Cascade);

            b.Entity<SaleItem>()
                .HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Purchase relations ---
            b.Entity<Purchase>()
                .HasOne(p => p.Supplier)
                .WithMany(s => s.Purchases)
                .HasForeignKey(p => p.SupplierId)
                .OnDelete(DeleteBehavior.SetNull);

            b.Entity<PurchaseItem>()
                .HasOne(i => i.Purchase)
                .WithMany(p => p.Items)
                .HasForeignKey(i => i.PurchaseId)
                .OnDelete(DeleteBehavior.Cascade);

            b.Entity<StockTransaction>()
                .HasOne(t => t.Product)
                .WithMany()
                .HasForeignKey(t => t.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
