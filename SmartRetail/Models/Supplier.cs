using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRetail.Models
{
    [Table("Suppliers")]
    public class Supplier
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(80)]
        public string Name { get; set; } = "";

        [StringLength(15)]
        public string Phone { get; set; } = "";

        [EmailAddress, StringLength(120)]
        public string Email { get; set; } = "";

        [StringLength(250)]
        public string Address { get; set; } = "";

        public List<Product> Products { get; set; } = new();
        public List<Purchase> Purchases { get; set; } = new();
    }
}
