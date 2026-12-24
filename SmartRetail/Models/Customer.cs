using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRetail.Models
{
    [Table("Customers")]
    public class Customer
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(80)]
        public string Name { get; set; } = "";

        [Required, StringLength(15)]
        public string Phone { get; set; } = "";

        [EmailAddress, StringLength(120)]
        public string Email { get; set; } = "";

        [StringLength(250)]
        public string Address { get; set; } = "";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // ---- Display helpers (computed from Sales, NOT stored) ----
        [NotMapped] public int TotalPurchases { get; set; }
        [NotMapped] public decimal TotalSpent { get; set; }
        [NotMapped] public DateTime LastPurchase { get; set; } = DateTime.Now;

        [NotMapped]
        public string Initials
        {
            get
            {
                var parts = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return "?";
                if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpper();
                return (parts[0][0].ToString() + parts[1][0].ToString()).ToUpper();
            }
        }

        public List<Sale> Sales { get; set; } = new();
    }
}
