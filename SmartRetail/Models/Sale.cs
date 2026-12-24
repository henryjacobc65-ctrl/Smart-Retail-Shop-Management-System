using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRetail.Models
{
    // Sale keeps old view names (Id, InvoiceNo, CustomerName, CustomerId,
    // Date, ItemCount, Amount, PaymentMethod, Status, Items) + new money fields.
    [Table("Sales")]
    public class Sale
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(30)]
        public string InvoiceNo { get; set; } = "";

        public int? CustomerId { get; set; }
        public Customer? Customer { get; set; }

        // Display name kept for old views.
        [StringLength(80)]
        public string CustomerName { get; set; } = "Walk-in";

        public int? UserId { get; set; }
        public User? User { get; set; }

        public DateTime Date { get; set; } = DateTime.Now;

        // Money breakdown (backend-validated, never trusted from JS alone).
        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Discount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Tax { get; set; }

        // GrandTotal stored; Amount kept as alias for old views.
        [Column(TypeName = "decimal(18,2)")]
        public decimal GrandTotal { get; set; }

        [NotMapped]
        public decimal Amount { get => GrandTotal; set => GrandTotal = value; }

        [NotMapped]
        public int ItemCount { get => Items?.Sum(i => i.Qty) ?? _itemCount; set => _itemCount = value; }
        private int _itemCount;

        [Required, StringLength(20)]
        public string PaymentMethod { get; set; } = "Cash"; // Cash | UPI | Card

        [Required, StringLength(20)]
        public string Status { get; set; } = "Completed";   // Completed | Pending

        public List<SaleItem> Items { get; set; } = new();
    }

    [Table("SaleItems")]
    public class SaleItem
    {
        [Key]
        public int Id { get; set; }

        public int SaleId { get; set; }
        public Sale? Sale { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Display name kept for old code.
        [StringLength(100)]
        public string ProductName { get; set; } = "";

        public int Qty { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [NotMapped]
        public decimal Total => Qty * Price;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get => Total; set { } }
    }

    // Old Inventory views only need Product; kept for compatibility.
    [NotMapped]
    public class InventoryItem
    {
        public Product Product { get; set; } = new();
    }
}
