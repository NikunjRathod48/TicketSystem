using System.ComponentModel.DataAnnotations;

namespace TicketSystem.DTOs
{
    public class AssignDTO
    {
        [Required]
        public int userId { get; set; }
    }
}
