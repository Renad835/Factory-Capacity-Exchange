using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using factorycapacityexchange.Data;
using factorycapacityexchange.DTOs;
using factorycapacityexchange.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace factorycapacityexchange.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly FactoryDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly string _issuer;
        private readonly string _audience;
        private readonly SymmetricSecurityKey _signingKey;

        public AuthController(
            FactoryDbContext context,
            IPasswordHasher<User> passwordHasher,
            IConfiguration configuration)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _issuer = configuration["Jwt:Issuer"]!;
            _audience = configuration["Jwt:Audience"]!;
            _signingKey = new SymmetricSecurityKey(
                Convert.FromBase64String(configuration["Jwt:SigningKey"]!));
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login(LoginDto loginDto)
        {
            var normalizedEmail = loginDto.Email.Trim().ToLowerInvariant();
            var user = await _context.Users
                .SingleOrDefaultAsync(user => user.Email.ToLower() == normalizedEmail);

            if (user is null)
            {
                return InvalidLogin();
            }

            var passwordCheck = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                loginDto.Password);

            if (passwordCheck == PasswordVerificationResult.Failed)
            {
                return InvalidLogin();
            }

            var now = DateTime.UtcNow;
            var expiresAtUtc = now.AddMinutes(30);
            var claims = new[]
            {
                new Claim("UserId", user.UserId.ToString()),
                new Claim("Email", user.Email),
                new Claim("Name", user.Name),
                new Claim("Role", user.Role)
            };

            var token = new JwtSecurityToken(
                issuer: _issuer,
                audience: _audience,
                claims: claims,
                notBefore: now,
                expires: expiresAtUtc,
                signingCredentials: new SigningCredentials(
                    _signingKey,
                    SecurityAlgorithms.HmacSha256));

            var response = new LoginResponseDto
            {
                AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAtUtc = expiresAtUtc,
                User = new UserDto
                {
                    UserId = user.UserId,
                    Name = user.Name,
                    Email = user.Email,
                    Phone = user.Phone,
                    Role = user.Role,
                    CreatedAt = user.CreatedAt
                }
            };

            return Ok(response);
        }

        private UnauthorizedObjectResult InvalidLogin()
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }
    }
}
