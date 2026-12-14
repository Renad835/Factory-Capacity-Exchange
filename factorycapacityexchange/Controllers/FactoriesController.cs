using factorycapacityexchange.Data;
using factorycapacityexchange.DTOs;
using factorycapacityexchange.Models;
using factorycapacityexchange.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace factorycapacityexchange.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FactoriesController : ControllerBase
    {
        private readonly FactoryDbContext _context;
        private readonly INotificationService _notificationService;

        public FactoriesController(FactoryDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<FactoryDto>>> GetFactories()
        {
            var factories = _context.Factories.AsQueryable();
            if (!User.IsInRole("Admin"))
            {
                factories = factories.Where(factory => factory.VerificationStatus == "Verified");
            }

            var results = await factories
                .OrderBy(factory => factory.FactoryName)
                .Select(ToDtoExpression())
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("me")]
        [Authorize(Roles = "Factory")]
        public async Task<ActionResult<FactoryDto>> GetMyFactory()
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var factory = await _context.Factories
                .Where(item => item.UserId == userId)
                .Select(ToDtoExpression())
                .FirstOrDefaultAsync();

            return factory is null ? NotFound() : Ok(factory);
        }

        [HttpGet("verified")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<FactoryDto>>> GetVerifiedFactories()
        {
            var factories = await _context.Factories
                .Where(factory => factory.VerificationStatus == "Verified")
                .OrderBy(factory => factory.FactoryName)
                .Select(ToDtoExpression())
                .ToListAsync();

            return Ok(factories);
        }

        [HttpGet("pending")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<FactoryDto>>> GetPendingFactories()
        {
            var factories = await _context.Factories
                .Where(factory => factory.VerificationStatus == "Pending")
                .OrderBy(factory => factory.FactoryName)
                .Select(ToDtoExpression())
                .ToListAsync();

            return Ok(factories);
        }

        [HttpGet("city/{city}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<FactoryDto>>> GetFactoriesByCity(string city)
        {
            var factories = _context.Factories
                .Where(factory => factory.City == city);

            if (!User.IsInRole("Admin"))
            {
                factories = factories.Where(factory => factory.VerificationStatus == "Verified");
            }

            var results = await factories
                .OrderBy(factory => factory.FactoryName)
                .Select(ToDtoExpression())
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<FactoryDto>> GetFactoryById(int id)
        {
            var factory = await _context.Factories
                .FirstOrDefaultAsync(item => item.FactoryId == id);

            if (factory is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin"))
            {
                var isOwner = User.IsInRole("Factory") &&
                              TryGetCurrentUserId(out var userId) &&
                              factory.UserId == userId;

                if (!isOwner && factory.VerificationStatus != "Verified")
                {
                    return NotFound();
                }
            }

            return Ok(ToDto(factory));
        }

        [HttpPost]
        [Authorize(Roles = "Factory")]
        public async Task<ActionResult<FactoryDto>> CreateFactory(CreateFactoryDto createFactoryDto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var isFactoryUser = await _context.Users
                .AnyAsync(user => user.UserId == userId && user.Role == "Factory");
            if (!isFactoryUser)
            {
                return Forbid();
            }

            if (await _context.Factories.AnyAsync(factory => factory.UserId == userId))
            {
                return Conflict("This user already has a factory profile.");
            }

            if (!TryNormalizeFactoryName(createFactoryDto.FactoryName, out var factoryName))
            {
                return BadRequest("FactoryName is required and cannot be whitespace.");
            }

            var factory = new Factory
            {
                UserId = userId,
                FactoryName = factoryName,
                City = NormalizeOptional(createFactoryDto.City),
                Address = NormalizeOptional(createFactoryDto.Address),
                Description = NormalizeOptional(createFactoryDto.Description),
                VerificationStatus = "Pending"
            };

            _context.Factories.Add(factory);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("This user already has a factory profile.");
            }

            return CreatedAtAction(nameof(GetFactoryById), new { id = factory.FactoryId }, ToDto(factory));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,Factory")]
        public async Task<ActionResult<FactoryDto>> UpdateFactory(int id, UpdateFactoryDto updateFactoryDto)
        {
            var factory = await _context.Factories
                .FirstOrDefaultAsync(item => item.FactoryId == id);

            if (factory is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") &&
                (!TryGetCurrentUserId(out var userId) || factory.UserId != userId))
            {
                return Forbid();
            }

            if (!TryNormalizeFactoryName(updateFactoryDto.FactoryName, out var factoryName))
            {
                return BadRequest("FactoryName is required and cannot be whitespace.");
            }

            factory.FactoryName = factoryName;
            factory.City = NormalizeOptional(updateFactoryDto.City);
            factory.Address = NormalizeOptional(updateFactoryDto.Address);
            factory.Description = NormalizeOptional(updateFactoryDto.Description);

            await _context.SaveChangesAsync();
            return Ok(ToDto(factory));
        }

        [HttpPatch("{id:int}/verification")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<FactoryDto>> UpdateVerificationStatus(
            int id,
            UpdateFactoryVerificationDto verificationDto)
        {
            var factory = await _context.Factories
                .FirstOrDefaultAsync(item => item.FactoryId == id);

            if (factory is null)
            {
                return NotFound();
            }

            var status = verificationDto.VerificationStatus?.Trim();
            if (status is not ("Verified" or "Rejected"))
            {
                return BadRequest("VerificationStatus must be either Verified or Rejected.");
            }

            if (factory.VerificationStatus == status)
            {
                return Ok(ToDto(factory));
            }

            factory.VerificationStatus = status;
            _notificationService.Stage(
                factory.UserId,
                "Factory verification updated",
                $"Your factory verification status is now {status}.");
            await _context.SaveChangesAsync();

            return Ok(ToDto(factory));
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
        }

        private static bool TryNormalizeFactoryName(string? value, out string normalized)
        {
            normalized = value?.Trim() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(normalized) && normalized.Length <= 150;
        }

        private static string? NormalizeOptional(string? value)
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            return normalized;
        }

        private static System.Linq.Expressions.Expression<Func<Factory, FactoryDto>> ToDtoExpression()
        {
            return factory => new FactoryDto
            {
                FactoryId = factory.FactoryId,
                FactoryName = factory.FactoryName,
                City = factory.City,
                Address = factory.Address,
                Description = factory.Description,
                VerificationStatus = factory.VerificationStatus,
                OnTimeDeliveryRate = factory.OnTimeDeliveryRate
            };
        }

        private static FactoryDto ToDto(Factory factory)
        {
            return new FactoryDto
            {
                FactoryId = factory.FactoryId,
                FactoryName = factory.FactoryName,
                City = factory.City,
                Address = factory.Address,
                Description = factory.Description,
                VerificationStatus = factory.VerificationStatus,
                OnTimeDeliveryRate = factory.OnTimeDeliveryRate
            };
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        {
            return exception.GetBaseException() is SqlException sqlException &&
                   (sqlException.Number == 2601 || sqlException.Number == 2627);
        }
    }
}
