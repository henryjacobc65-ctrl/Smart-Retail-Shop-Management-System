using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRetail.Models
{
    [Table("Purchases")]
    public class Purchase
    {
        [Key]
        public int Id { get; set; }

        public int? SupplierId { get; set; }
        public Supplier? Supplier { get; set; }

        [StringLength(80)]
        public string SupplierName { get; set; } = "";

        public int? UserId { get; set; }
        public User? User { get; set; }

        public DateTime Date { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [NotMapped]
        public int ItemCount { get => Items?.Sum(i => i.Quantity) ?? 0; }

        public List<PurchaseItem> Items { get; set; } = new();
    }

    [Table("PurchaseItems")]
    public class PurchaseItem
    {
        [Key]
        public int Id { get; set; }

        public int PurchaseId { get; set; }
        public Purchase? Purchase { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [StringLength(100)]
        public string ProductName { get; set; } = "";

        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitCost { get; set; }

        [NotMapped]
        public decimal Total => Quantity * UnitCost;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalCost { get => Total; set { } }
    }

    [Table("StockTransactions")]
    public class StockTransaction
    {
        [Key]
        public int Id { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [Required, StringLength(10)]
        public string TransactionType { get; set; } = "IN"; // IN | OUT

        public int Quantity { get; set; }

        [StringLength(40)]
        public string Reference { get; set; } = ""; // e.g. invoice no or "Restock"

        public DateTime Date { get; set; } = DateTime.Now;
    }
}
