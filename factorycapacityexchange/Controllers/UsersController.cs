using factorycapacityexchange.Data;
using factorycapacityexchange.DTOs;
using factorycapacityexchange.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace factorycapacityexchange.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly FactoryDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        private bool IsCurrentUser(int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out var currentUserId) &&
                   currentUserId == userId;
        }

        public UsersController(
            FactoryDbContext context,
            IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
        {
            var users = await _context.Users
                .Select(user => new UserDto
                {
                    UserId = user.UserId,
                    Name = user.Name,
                    Email = user.Email,
                    Phone = user.Phone,
                    Role = user.Role,
                    CreatedAt = user.CreatedAt
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<UserDto>> GetUserById(int id)
        {
            if (!User.IsInRole("Admin") && !IsCurrentUser(id))
            {
                return Forbid();
            }

            var user = await _context.Users
                .Where(user => user.UserId == id)
                .Select(user => new UserDto
                {
                    UserId = user.UserId,
                    Name = user.Name,
                    Email = user.Email,
                    Phone = user.Phone,
                    Role = user.Role,
                    CreatedAt = user.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (user is null)
            {
                return NotFound();
            }

            return Ok(user);
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<UserDto>> CreateUser(CreateUserDto createUserDto)
        {
            var normalizedEmail = NormalizeEmail(createUserDto.Email);

            if (await _context.Users.AnyAsync(user => user.Email.ToLower() == normalizedEmail))
            {
                return Conflict("A user with this email already exists.");
            }

            var user = new User
            {
                Name = createUserDto.Name.Trim(),
                Email = normalizedEmail,
                Phone = NormalizePhone(createUserDto.Phone),
                Role = createUserDto.Role
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, createUserDto.Password);

            _context.Users.Add(user);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("A user with this email already exists.");
            }

            return CreatedAtAction(
                nameof(GetUserById),
                new { id = user.UserId },
                ToUserDto(user));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<UserDto>> UpdateUser(int id, UpdateUserDto updateUserDto)
        {
            if (!User.IsInRole("Admin") && !IsCurrentUser(id))
            {
                return Forbid();
            }

            var user = await _context.Users.FindAsync(id);

            if (user is null)
            {
                return NotFound();
            }

            var normalizedEmail = NormalizeEmail(updateUserDto.Email);

            if (await _context.Users.AnyAsync(
                existingUser => existingUser.UserId != id &&
                                existingUser.Email.ToLower() == normalizedEmail))
            {
                return Conflict("A user with this email already exists.");
            }

            user.Name = updateUserDto.Name.Trim();
            user.Email = normalizedEmail;
            user.Phone = NormalizePhone(updateUserDto.Phone);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("A user with this email already exists.");
            }

            return Ok(ToUserDto(user));
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user is null)
            {
                return NotFound();
            }

            var hasRelatedRecords =
                await _context.Companies.AnyAsync(company => company.UserId == id) ||
                await _context.Factories.AnyAsync(factory => factory.UserId == id) ||
                await _context.Notifications.AnyAsync(notification => notification.UserId == id) ||
                await _context.Messages.AnyAsync(message =>
                    message.SenderId == id || message.ReceiverId == id);

            if (hasRelatedRecords)
            {
                return Conflict("The user cannot be deleted because related records exist.");
            }

            _context.Users.Remove(user);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is SqlException sqlException && sqlException.Number == 547)
            {
                return Conflict("The user cannot be deleted because related records exist.");
            }

            return NoContent();
        }

        private static string NormalizeEmail(string email)
        {
            return email.Trim().ToLowerInvariant();
        }

        private static string? NormalizePhone(string? phone)
        {
            return string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        {
            return exception.InnerException is SqlException sqlException &&
                   (sqlException.Number == 2601 || sqlException.Number == 2627);
        }

        private static UserDto ToUserDto(User user)
        {
            return new UserDto
            {
                UserId = user.UserId,
                Name = user.Name,
                Email = user.Email,
                Phone = user.Phone,
                Role = user.Role,
                CreatedAt = user.CreatedAt
            };
        }
    }
}
