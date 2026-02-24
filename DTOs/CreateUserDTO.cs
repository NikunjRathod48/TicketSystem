using System.ComponentModel.DataAnnotations;
using TicketSystem.Models;

namespace TicketSystem.DTOs
{
    public class CreateUserDTO
    {
        [Required]
        public string name { get; set; }

        [Required]
        [EmailAddress]
        public string email { get; set; }

        [Required]
        [MinLength(6, ErrorMessage = "Password must be at least 8 characters long.")]
        public string password { get; set; }

        [Required]
        public string role { get; set; }
    }
}
