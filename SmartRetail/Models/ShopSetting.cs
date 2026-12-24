using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRetail.Models
{
    /// <summary>
    /// Single-row table (always Id = 1) that stores the shop details shown on the
    /// Settings page. Keeping it in the database (instead of hard-coded HTML)
    /// means "Save Changes" really persists.
    /// </summary>
    [Table("ShopSettings")]
    public class ShopSetting
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string ShopName { get; set; } = "Smart Retail Store";

        [StringLength(15)]
        public string Phone { get; set; } = "";

        [EmailAddress, StringLength(120)]
        public string Email { get; set; } = "";

        [StringLength(250)]
        public string Address { get; set; } = "";

        [StringLength(20)]
        public string GstNumber { get; set; } = "";
    }
}
