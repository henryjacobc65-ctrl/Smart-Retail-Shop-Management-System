using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRetail.Models
{
    // App login user. Passwords are NEVER stored plain-text (see PasswordHasher).
    [Table("Users")]
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required, StringLength(80)]
        public string Name { get; set; } = "";

        [Required, StringLength(120)]
        public string Email { get; set; } = "";

        // PBKDF2 hash string (salt.iterations.hash), not the password itself.
        [Required]
        public string PasswordHash { get; set; } = "";

        [Required, StringLength(20)]
        public string Role { get; set; } = "Staff"; // Admin | Staff

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
