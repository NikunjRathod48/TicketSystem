using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TicketSystem.DTOs;
using TicketSystem.Models;

namespace TicketSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CommentsController : ControllerBase
    {
        #region Configuration
        private readonly IConfiguration _config;
        private readonly TicketSystemContext _context;

        public CommentsController(IConfiguration _config, TicketSystemContext _context)
        {
            this._config = _config;
            this._context = _context;
        }
        #endregion

        #region Create Comment
        [Authorize(Roles = "MANAGER, SUPPORT, USER")]
        [HttpPost("/tickets/{id}/comments")]
        public async Task<IActionResult> CreateComment(int id, CommentDTO dto)
        {
            try
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userRole = User.FindFirstValue(ClaimTypes.Role);

                if (!int.TryParse(userIdClaim, out int Id))
                {
                    return Unauthorized();
                }

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == Id);

                if (user == null)
                {
                    return Unauthorized();
                }

                var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id);

                if (ticket == null)
                {
                    return NotFound();
                }

                bool isAllowed = false;

                if(userRole == "MANAGER")
                {
                    isAllowed = true;

                }
                else if(userRole == "SUPPORT" && ticket.AssignedTo == Id)
                {
                    isAllowed = true;
                }
                else if(userRole == "USER" && ticket.CreatedBy == Id)
                {
                    isAllowed = true;
                }

                if (!isAllowed)
                {
                    return Forbid();
                }

                var comment = new TicketComment
                {
                    Comment = dto.comment,
                    TicketId = id,
                    UserId = Id
                };

                _context.TicketComments.Add(comment);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    id = comment.Id,
                    comment = comment.Comment,
                    user = new
                    {
                        id = comment.UserId,
                        name = comment.User.Name,
                        email = comment.User.Email,
                        role = new
                        {
                            id = user.Id,
                            name = user.Name
                        },
                        created_at = user.CreatedAt
                    },
                    created_at = comment.CreatedAt
                });
            }
            catch(Exception ex)
            {
                return StatusCode(500, $"Error : {ex.Message}");
            }
        }
        #endregion

        #region Get All Comment
        [Authorize(Roles = "MANAGER, SUPPORT, USER")]
        [HttpGet("/tickets/{id}/comments")]
        public async Task<IActionResult> GetAllComments(int id)
        {
            try
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userRole = User.FindFirstValue(ClaimTypes.Role);

                if(!int.TryParse(userIdClaim, out int Id))
                {
                    return Unauthorized();
                }

                var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id);

                if (ticket == null)
                {
                    return NotFound();
                }

                bool isAllowed = false;

                if (userRole == "MANAGER")
                {
                    isAllowed = true;

                }
                else if (userRole == "SUPPORT" && ticket.AssignedTo == Id)
                {
                    isAllowed = true;
                }
                else if (userRole == "USER" && ticket.CreatedBy == Id)
                {
                    isAllowed = true;
                }

                if (!isAllowed)
                {
                    return Forbid();
                }

                var comments = await _context.TicketComments
                    .Where(t => t.TicketId == id)
                    .Include(c => c.User)
                        .ThenInclude(u => u.Role)
                    .Select(c => new
                    {
                        id = c.Id,
                        comment = c.Comment,
                        user = new
                        {
                            id = c.User.Id,
                            name = c.User.Name,
                            email = c.User.Email,
                            role = new
                            {
                                id = c.User.Role.Id,
                                name = c.User.Role.Name
                            },
                            created_at = c.User.CreatedAt
                        },
                        created_at = c.CreatedAt
                    }).ToListAsync();

                return Ok(comments);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error : {ex.Message}");
            }
        }
        #endregion

        #region Edit Comment
        [Authorize(Roles = "MANAGER, USER")]
        [HttpPatch("/comments/{id}")]
        public async Task<IActionResult> UpdateComment(int id, CommentDTO dto)
        {
            try
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(userIdClaim, out int Id))
                {
                    return Unauthorized();
                }

                var userRole = User.FindFirstValue(ClaimTypes.Role);

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == Id);

                if (user == null)
                {
                    return Unauthorized();
                }

                var comment = await _context.TicketComments.FirstOrDefaultAsync(t => t.Id == id);

                if (comment == null)
                {
                    return NotFound();
                }

                if(comment.UserId != Id && userRole != "MANAGER")
                {
                    return BadRequest();
                }

                comment.Comment = dto.comment;

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    id = comment.Id,
                    comment = comment.Comment,
                    user = new
                    {
                        id = comment.UserId,
                        name = comment.User.Name,
                        email = comment.User.Email,
                        role = new
                        {
                            id = user.Id,
                            name = user.Name
                        },
                        created_at = user.CreatedAt
                    },
                    created_at = comment.CreatedAt
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error : {ex.Message}");
            }
        }
        #endregion

        #region Delete Comment
        [Authorize(Roles = "MANAGER, USER")]
        [HttpDelete("/comments/{id}")]
        public async Task<IActionResult> DeleteComment(int id)
        {
            try
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(userIdClaim, out int Id))
                {
                    return Unauthorized();
                }

                var userRole = User.FindFirstValue(ClaimTypes.Role);

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == Id);

                if (user == null)
                {
                    return Unauthorized();
                }

                var comment = await _context.TicketComments.FirstOrDefaultAsync(t => t.Id == id);

                if (comment == null)
                {
                    return NotFound();
                }

                if (comment.UserId != Id && userRole != "MANAGER")
                {
                    return BadRequest();
                }

                _context.TicketComments.Remove(comment);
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
