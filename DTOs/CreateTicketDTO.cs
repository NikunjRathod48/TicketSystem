using System.ComponentModel.DataAnnotations;
using static TicketSystem.DTOs.TicketEnums;

namespace TicketSystem.DTOs
{
    public class CreateTicketDTO
    {
        [Required]
        [MinLength(5, ErrorMessage = "Title must be at least 5 characters long.")]
        public string title { get; set; }

        [Required]
        [MinLength(10, ErrorMessage = "Description must be at least 10 characters long.")]
        public string description { get; set; }

        [Required]
        public TicketPriority priority { get; set; }
    }
}
