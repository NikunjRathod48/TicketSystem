using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketSystem.DTOs;
using TicketSystem.Models;

namespace TicketSystem.Controllers
{
    [Authorize(Roles = "MANAGER")]
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        #region Configuration
        private readonly IConfiguration _config;
        private readonly TicketSystemContext _context;

        public UsersController(IConfiguration _config, TicketSystemContext _context)
        {
            this._config = _config;
            this._context = _context;
        }
        #endregion

        #region Create User
        [HttpPost("/users")]
        public async Task<IActionResult> CreateUser(CreateUserDTO dto)
        {
            try
            {
                if (await _context.Users.AnyAsync(u => u.Email == dto.email))
                {
                    return BadRequest();
                }

                var hasher = new PasswordHasher<User>();
                var hashedPassword = hasher.HashPassword(null, dto.password);

                var roleId = await _context.Roles.Where(r => r.Name == dto.role).Select(r => r.Id).FirstOrDefaultAsync();

                Console.WriteLine($"Role ID for '{dto.role}': {roleId}");

                var user = new User
                {
                    Name = dto.name,
                    Email = dto.email,
                    Password = hashedPassword,
                    RoleId = roleId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    id = user.Id,
                    name = user.Name,
                    email = user.Email,
                    role = new
                    {
                        id = roleId,
                        name = dto.role
                    },
                    created_at = user.CreatedAt
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error : {ex.Message}");
            }
        }
        #endregion

        #region Get All Users
        [HttpGet("/users")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var users = await _context.Users
                    .Select(u => new
                    {
                        u.Id,
                        u.Name,
                        u.Email,
                        role = new
                        {
                            id = u.Role.Id,
                            name = u.Role.Name
                        },
                        u.CreatedAt
                    }).ToListAsync();

                return Ok(users);
            }catch(Exception ex)
                    {
                        return StatusCode(500, $"Error : {ex.Message}");
                    }
                }
        #endregion
    }
}