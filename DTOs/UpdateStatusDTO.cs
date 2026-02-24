using System.ComponentModel.DataAnnotations;
using static TicketSystem.DTOs.TicketEnums;

namespace TicketSystem.DTOs
{
    public class UpdateStatusDTO
    {
        [Required]
        public TicketStatus status { get; set; }
    }
}
