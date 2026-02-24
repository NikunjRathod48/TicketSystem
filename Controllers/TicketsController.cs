using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Sockets;
using System.Security.Claims;
using TicketSystem.DTOs;
using TicketSystem.Models;

namespace TicketSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TicketsController : ControllerBase
    {
        #region Configuration
        private readonly IConfiguration _config;
        private readonly TicketSystemContext _context;

        public TicketsController(IConfiguration _config, TicketSystemContext _context)
        {
            this._config = _config;
            this._context = _context;
        }
        #endregion

        #region Create Ticket
        [Authorize(Roles = "MANAGER, USER")]
        [HttpPost("/tickets")]
        public async Task<IActionResult> CreateTicket(CreateTicketDTO dto)
        {
            try {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(userIdClaim, out int Id))
                {
                    return Unauthorized();
                }

                var ticket = new Ticket
                {
                    Title = dto.title,
                    Description = dto.description,
                    Priority = dto.priority.ToString(),
                    CreatedBy = Id,
                };

                _context.Tickets.Add(ticket);
                await _context.SaveChangesAsync();

                var createdTicket = await _context.Tickets
                    .Include(t => t.CreatedByNavigation)
                        .ThenInclude(t => t.Role)
                    .Include(t => t.AssignedToNavigation)
                        .ThenInclude(t => t.Role)
                    .FirstOrDefaultAsync(t => t.Id == ticket.Id);

                if(createdTicket == null)
                {
                    return StatusCode(500, "Failed to load created ticket");
                }

                return Ok(new
                {
                    id = createdTicket.Id,
                    title = createdTicket.Title,
                    description = createdTicket.Description,
                    status = createdTicket.Status,
                    priority = createdTicket.Priority,
                    created_by = new
                    {
                        id = createdTicket.CreatedByNavigation.Id,
                        name = createdTicket.CreatedByNavigation.Name,
                        email = createdTicket.CreatedByNavigation.Email,
                        role = new
                        {
                            id = createdTicket.CreatedByNavigation.Role.Id,
                            name = createdTicket.CreatedByNavigation.Role.Name
                        },
                        created_at = createdTicket.CreatedByNavigation.CreatedAt,
                    },
                    assigned_to = new
                    {
                        id = createdTicket.AssignedToNavigation?.Id,
                        name = createdTicket.AssignedToNavigation?.Name,
                        email = createdTicket.AssignedToNavigation?.Email,
                        role = new
                        {
                            id = createdTicket.AssignedToNavigation?.Role.Id,
                            name = createdTicket.AssignedToNavigation?.Role.Name
                        },
                        created_at = createdTicket.AssignedToNavigation?.CreatedAt,
                    },
                    created_at = createdTicket.CreatedAt,
                });
            }
            catch(Exception ex)
            {
                return StatusCode(500, "An error occurred while creating the ticket: " + ex.Message);
            }
        }
        #endregion

        #region Get All Tickets
        [Authorize(Roles = "MANAGER, USER, SUPPORT")]
        [HttpGet("/tickets")]
        public async Task<IActionResult> GetAllTickets()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userRole = User.FindFirstValue(ClaimTypes.Role);

            if(!int.TryParse(userIdClaim, out int Id))
            {
                return Unauthorized();
            }

            var query = _context.Tickets.AsQueryable();

            if (userRole == "SUPPORT")
            {
                query = query.Where(t => t.AssignedTo == Id);
            }
            else if (userRole == "USER")
            {
                query = query.Where(t => t.CreatedBy == Id);
            }

            var tickets = await query
                .Include(t => t.CreatedByNavigation)
                    .ThenInclude(u => u.Role)
                .Include(t => t.AssignedToNavigation)
                    .ThenInclude(u => u.Role)
                .Select(ticket => new {
                    id = ticket.Id,
                    title = ticket.Title,
                    description = ticket.Description,
                    status = ticket.Status,
                    priority = ticket.Priority,
                    created_by = new
                    {
                        id = ticket.CreatedByNavigation.Id,
                        name = ticket.CreatedByNavigation.Name,
                        email = ticket.CreatedByNavigation.Email,
                        role = new
                        {
                            id = ticket.CreatedByNavigation.Role.Id,
                            name = ticket.CreatedByNavigation.Role.Name
                        },
                        created_at = ticket.CreatedByNavigation.CreatedAt
                    },
                    assigned_by = ticket.AssignedToNavigation == null ? null : new
                    {
                        id = ticket.AssignedToNavigation.Id,
                        name = ticket.AssignedToNavigation.Name,
                        email = ticket.AssignedToNavigation.Email,
                        role = new
                        {
                            id = ticket.AssignedToNavigation.Role.Id,
                            name = ticket.AssignedToNavigation.Role.Name
                        },
                        created_at = ticket.AssignedToNavigation.CreatedAt
                    },
                    created_at = ticket.CreatedAt
                }).ToListAsync();

            return Ok(tickets);
        }
        #endregion

        #region Update Status
        [Authorize(Roles = "MANAGER, SUPPORT")]
        [HttpPatch("/tickets/{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, UpdateStatusDTO dto)
        {
            try
            {
                var ticket = await _context.Tickets.FirstOrDefaultAsync(ticket => ticket.Id == id);

                if (ticket == null)
                {
                    return NotFound();
                }

                var currentStatus = ticket.Status;
                var newStatus = dto.status.ToString();

                if(currentStatus == "CLOSED")
                {
                    return BadRequest("Ticket is already Closed");
                }

                bool isValidTransition =
                    (currentStatus == "OPEN" && newStatus == "IN_PROGRESS") ||
                    (currentStatus == "IN_PROGRESS" && newStatus == "RESOLVED") ||
                    (currentStatus == "RESOLVED" && newStatus == "CLOSED");

                if (!isValidTransition)
                {
                    return BadRequest($"Invalid Transistion From {currentStatus} to {newStatus}");
                }

                ticket.Status = dto.status.ToString();

                await _context.SaveChangesAsync();

                var updatedTicket = await _context.Tickets
                    .Include(t => t.CreatedByNavigation)
                        .ThenInclude(t => t.Role)
                    .Include(t => t.AssignedToNavigation)
                        .ThenInclude(t => t.Role)
                    .FirstOrDefaultAsync(t => t.Id == ticket.Id);

                if (updatedTicket == null)
                {
                    return StatusCode(500, "Failed to load updated ticket");
                }

                return Ok(new
                {
                    id = updatedTicket.Id,
                    title = updatedTicket.Title,
                    description = updatedTicket.Description,
                    status = updatedTicket.Status,
                    priority = updatedTicket.Priority,
                    created_by = new
                    {
                        id = updatedTicket.CreatedByNavigation.Id,
                        name = updatedTicket.CreatedByNavigation.Name,
                        email = updatedTicket.CreatedByNavigation.Email,
                        role = new
                        {
                            id = updatedTicket.CreatedByNavigation.Role.Id,
                            name = updatedTicket.CreatedByNavigation.Role.Name
                        },
                        created_at = updatedTicket.CreatedByNavigation.CreatedAt,
                    },
                    assigned_to = new
                    {
                        id = updatedTicket.AssignedToNavigation?.Id,
                        name = updatedTicket.AssignedToNavigation?.Name,
                        email = updatedTicket.AssignedToNavigation?.Email,
                        role = new
                        {
                            id = updatedTicket.AssignedToNavigation?.Role.Id,
                            name = updatedTicket.AssignedToNavigation?.Role.Name
                        },
                        created_at = updatedTicket.AssignedToNavigation?.CreatedAt,
                    },
                    created_at = updatedTicket.CreatedAt,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error : {ex.Message}");
            }
        }
        #endregion

        #region Assign
        [Authorize(Roles = "MANAGER, SUPPORT")]
        [HttpPatch("/tickets/{id}/assign")]
        public async Task<IActionResult> Assign(int id, AssignDTO dto)
        {
            try
            {
                var ticket = await _context.Tickets.FirstOrDefaultAsync(ticket => ticket.Id == id);

                if (ticket == null)
                {
                    return NotFound();
                }

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == dto.userId);

                if(user == null)
                {
                    return NotFound();
                }

                if(user.Role.Name != "SUPPORT") {
                    return BadRequest("User is not a support staff");
                }

                ticket.AssignedTo = dto.userId;

                await _context.SaveChangesAsync();

                var updatedTicket = await _context.Tickets
                    .Include(t => t.CreatedByNavigation)
                        .ThenInclude(t => t.Role)
                    .Include(t => t.AssignedToNavigation)
                        .ThenInclude(t => t.Role)
                    .FirstOrDefaultAsync(t => t.Id == ticket.Id);

                if (updatedTicket == null)
                {
                    return StatusCode(500, "Failed to load updated ticket");
                }

                return Ok(new
                {
                    id = updatedTicket.Id,
                    title = updatedTicket.Title,
                    description = updatedTicket.Description,
                    status = updatedTicket.Status,
                    priority = updatedTicket.Priority,
                    created_by = new
                    {
                        id = updatedTicket.CreatedByNavigation.Id,
                        name = updatedTicket.CreatedByNavigation.Name,
                        email = updatedTicket.CreatedByNavigation.Email,
                        role = new
                        {
                            id = updatedTicket.CreatedByNavigation.Role.Id,
                            name = updatedTicket.CreatedByNavigation.Role.Name
                        },
                        created_at = updatedTicket.CreatedByNavigation.CreatedAt,
                    },
                    assigned_to = new
                    {
                        id = updatedTicket.AssignedToNavigation?.Id,
                        name = updatedTicket.AssignedToNavigation?.Name,
                        email = updatedTicket.AssignedToNavigation?.Email,
                        role = new
                        {
                            id = updatedTicket.AssignedToNavigation?.Role.Id,
                            name = updatedTicket.AssignedToNavigation?.Role.Name
                        },
                        created_at = updatedTicket.AssignedToNavigation?.CreatedAt,
                    },
                    created_at = updatedTicket.CreatedAt,
                });
            }
            catch(Exception ex)
            {
                return StatusCode(500, $"Error : {ex.Message}");
            }
        }
        #endregion

        #region Delete Ticket
        [Authorize(Roles = "MANAGER")]
        [HttpDelete("/tickets/{id}")]
        public async Task<IActionResult> DeleteTicket(int id)
        {
            try
            {

                var ticket = await _context.Tickets.FirstOrDefaultAsync(ticket => ticket.Id == id);

                if (ticket == null)
                {
                    return NotFound();
                }

                _context.Tickets.Remove(ticket);
                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error : {ex.Message}");
            }
        }
        #endregion
    }
}
