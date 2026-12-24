using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRetail.Models
{
    // Product keeps the EXACT property names the Razor views already use
    // (Id, Name, Sku, CategoryId, CategoryName, Supplier, PurchasePrice,
    //  SellingPrice, Stock, MinStock, Icon, Color, LastUpdated, Status),
    // so no frontend rewrite is needed. New FK columns are added alongside.
    [Table("Products")]
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = "";

        [StringLength(30)]
        public string Sku { get; set; } = "";

        // Main category FK.
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Denormalised name kept so existing views (p.CategoryName) keep working.
        [StringLength(60)]
        public string CategoryName { get; set; } = "";

        [StringLength(300)]
        public string Description { get; set; } = "";

        // Optional supplier link (nullable so old data still works).
        public int? SupplierId { get; set; }
        public Supplier? SupplierRef { get; set; }

        // Display supplier name kept for old views (p.Supplier).
        [StringLength(80)]
        public string Supplier { get; set; } = "";

        [Range(0, 1000000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PurchasePrice { get; set; }

        [Range(0, 1000000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal SellingPrice { get; set; }

        // Maps to StockQuantity column; property name unchanged for views.
        [Range(0, int.MaxValue)]
        public int Stock { get; set; }

        // Maps to ReorderLevel column; property name unchanged for views.
        [Range(0, int.MaxValue)]
        public int MinStock { get; set; }

        [StringLength(50)]
        public string Icon { get; set; } = "fa-box";

        [StringLength(20)]
        public string Color { get; set; } = "#0F5257";

        public DateTime LastUpdated { get; set; } = DateTime.Now;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Derived status — same logic as before, easy viva explanation.
        [NotMapped]
        public string Status => Stock <= 0 ? "Out of Stock" : Stock <= MinStock ? "Low Stock" : "In Stock";

        [NotMapped]
        public bool IsLowStock => Stock > 0 && Stock <= MinStock;
    }
}
