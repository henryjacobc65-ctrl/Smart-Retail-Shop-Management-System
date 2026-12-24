using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRetail.Models
{
    // Display-friendly category. Keeps old UI fields (Icon/Color) so Razor stays unchanged.
    [Table("Categories")]
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(60)]
        public string Name { get; set; } = "";

        [StringLength(250)]
        public string Description { get; set; } = "";

        // UI-only decoration (kept so existing cards render identically).
        [StringLength(50)]
        public string Icon { get; set; } = "fa-tag";

        [StringLength(20)]
        public string Color { get; set; } = "#0F5257";

        // Not stored: computed for the cards ("N products").
        [NotMapped]
        public int ProductCount { get; set; }

        public List<Product> Products { get; set; } = new();
    }
}
