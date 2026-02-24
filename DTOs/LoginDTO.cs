using System.ComponentModel.DataAnnotations;

namespace TicketSystem.DTOs
{
    public class LoginDTO
    {
        [Required]
        [EmailAddress]
        public string email { get; set; }

        [Required]
        [MinLength(6, ErrorMessage = "Password must be at least 8 characters long.")]
        public string password { get; set; }
    }
}
