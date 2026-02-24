using System.ComponentModel.DataAnnotations;

namespace TicketSystem.DTOs
{
    public class CommentDTO
    {
        [Required]
        public string comment { get; set; }
    }
}
