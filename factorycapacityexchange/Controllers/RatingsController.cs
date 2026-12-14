using System.Linq.Expressions;
using factorycapacityexchange.Data;
using factorycapacityexchange.DTOs;
using factorycapacityexchange.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace factorycapacityexchange.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Company,Factory")]
    public class RatingsController : ControllerBase
    {
        private static readonly Expression<Func<Rating, RatingDto>> RatingProjection = rating => new RatingDto
        {
            RatingId = rating.RatingId,
            OrderId = rating.OrderId,
            CompanyId = rating.CompanyId,
            CompanyName = rating.Company.CompanyName,
            FactoryId = rating.FactoryId,
            FactoryName = rating.Factory.FactoryName,
            Score = rating.Score,
            Review = rating.Review,
            CreatedAt = rating.CreatedAt
        };

        private readonly FactoryDbContext _context;

        public RatingsController(FactoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RatingDto>>> GetRatings()
        {
            var ratings = _context.Ratings.AsQueryable();

            if (!User.IsInRole("Admin") && User.IsInRole("Company"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var companyId = await GetCompanyIdForUserAsync(userId);
                if (companyId is null)
                {
                    return Ok(Array.Empty<RatingDto>());
                }

                ratings = ratings.Where(rating => rating.CompanyId == companyId.Value);
            }
            else if (!User.IsInRole("Admin") && User.IsInRole("Factory"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var factoryId = await GetFactoryIdForUserAsync(userId);
                if (factoryId is null)
                {
                    return Ok(Array.Empty<RatingDto>());
                }

                ratings = ratings.Where(rating => rating.FactoryId == factoryId.Value);
            }

            var results = await ratings
                .OrderBy(rating => rating.CreatedAt)
                .ThenBy(rating => rating.RatingId)
                .Select(RatingProjection)
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<RatingDto>> GetRatingById(int id)
        {
            var ratings = _context.Ratings.AsQueryable();

            if (!User.IsInRole("Admin") && User.IsInRole("Company"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return NotFound();
                }

                var companyId = await GetCompanyIdForUserAsync(userId);
                if (companyId is null)
                {
                    return NotFound();
                }

                ratings = ratings.Where(rating => rating.CompanyId == companyId.Value);
            }
            else if (!User.IsInRole("Admin") && User.IsInRole("Factory"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return NotFound();
                }

                var factoryId = await GetFactoryIdForUserAsync(userId);
                if (factoryId is null)
                {
                    return NotFound();
                }

                ratings = ratings.Where(rating => rating.FactoryId == factoryId.Value);
            }

            var result = await ratings
                .Where(rating => rating.RatingId == id)
                .Select(RatingProjection)
                .FirstOrDefaultAsync();

            return result is null ? NotFound() : Ok(result);
        }

        [HttpPost("~/api/Orders/{orderId:int}/rating")]
        [Authorize(Roles = "Company")]
        public async Task<ActionResult<RatingDto>> CreateRating(int orderId, CreateRatingDto createRatingDto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var companyId = await GetCompanyIdForUserAsync(userId);
            if (companyId is null)
            {
                return Forbid();
            }

            var order = await _context.Orders
                .Include(item => item.Company)
                .Include(item => item.Factory)
                .FirstOrDefaultAsync(item => item.OrderId == orderId);

            if (order is null)
            {
                return NotFound("The order was not found.");
            }

            if (order.CompanyId != companyId.Value || order.Company.UserId != userId)
            {
                return Forbid();
            }

            if (order.CurrentStatus != "Delivered")
            {
                return Conflict("The order must be Delivered before it can be rated.");
            }

            if (createRatingDto.Score < 1 || createRatingDto.Score > 5)
            {
                return BadRequest("Score must be an integer from 1 to 5.");
            }

            var review = createRatingDto.Review?.Trim();
            if (review?.Length > 500)
            {
                return BadRequest("Review cannot exceed 500 characters.");
            }

            if (await _context.Ratings.AnyAsync(rating => rating.OrderId == orderId))
            {
                return Conflict("This order has already been rated.");
            }

            var rating = new Rating
            {
                OrderId = order.OrderId,
                CompanyId = order.CompanyId,
                FactoryId = order.FactoryId,
                Score = createRatingDto.Score,
                Review = review
            };

            _context.Ratings.Add(rating);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                _context.Entry(rating).State = EntityState.Detached;
                return Conflict("This order has already been rated.");
            }

            var result = new RatingDto
            {
                RatingId = rating.RatingId,
                OrderId = rating.OrderId,
                CompanyId = rating.CompanyId,
                CompanyName = order.Company.CompanyName,
                FactoryId = rating.FactoryId,
                FactoryName = order.Factory.FactoryName,
                Score = rating.Score,
                Review = rating.Review,
                CreatedAt = rating.CreatedAt
            };

            return CreatedAtAction(nameof(GetRatingById), new { id = rating.RatingId }, result);
        }

        private Task<int?> GetCompanyIdForUserAsync(int userId)
        {
            return _context.Companies
                .Where(company => company.UserId == userId)
                .Select(company => (int?)company.CompanyId)
                .FirstOrDefaultAsync();
        }

        private Task<int?> GetFactoryIdForUserAsync(int userId)
        {
            return _context.Factories
                .Where(factory => factory.UserId == userId)
                .Select(factory => (int?)factory.FactoryId)
                .FirstOrDefaultAsync();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        {
            return exception.GetBaseException() is SqlException sqlException &&
                   (sqlException.Number == 2601 || sqlException.Number == 2627);
        }
    }
}
