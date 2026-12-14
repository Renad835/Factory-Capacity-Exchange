using System.Linq.Expressions;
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
    public class QuotationsController : ControllerBase
    {
        private static readonly Expression<Func<Quotation, QuotationDto>> QuotationProjection =
            quotation => new QuotationDto
            {
                QuotationId = quotation.QuotationId,
                RequestId = quotation.RequestId,
                ProductName = quotation.Request.ProductName,
                CompanyId = quotation.Request.CompanyId,
                CompanyName = quotation.Request.Company.CompanyName,
                FactoryId = quotation.FactoryId,
                FactoryName = quotation.Factory.FactoryName,
                Price = quotation.Price,
                DeliveryDays = quotation.DeliveryDays,
                Notes = quotation.Notes,
                Status = quotation.Status,
                CreatedAt = quotation.CreatedAt
            };

        private readonly FactoryDbContext _context;
        private readonly INotificationService _notificationService;

        public QuotationsController(FactoryDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<QuotationDto>>> GetQuotations()
        {
            var quotations = _context.Quotations.AsQueryable();

            if (!User.IsInRole("Admin") && User.IsInRole("Factory"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var factoryId = await GetFactoryIdForUserAsync(userId);
                if (factoryId is null)
                {
                    return Ok(Array.Empty<QuotationDto>());
                }

                quotations = quotations.Where(quotation => quotation.FactoryId == factoryId.Value);
            }
            else if (!User.IsInRole("Admin") && User.IsInRole("Company"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var companyId = await GetCompanyIdForUserAsync(userId);
                if (companyId is null)
                {
                    return Ok(Array.Empty<QuotationDto>());
                }

                quotations = quotations.Where(quotation =>
                    quotation.Request.CompanyId == companyId.Value);
            }

            var results = await quotations
                .Select(QuotationProjection)
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<QuotationDto>> GetQuotationById(int id)
        {
            var quotations = _context.Quotations.AsQueryable();

            if (!User.IsInRole("Admin") && User.IsInRole("Factory"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var factoryId = await GetFactoryIdForUserAsync(userId);
                if (factoryId is null)
                {
                    return NotFound();
                }

                quotations = quotations.Where(quotation => quotation.FactoryId == factoryId.Value);
            }
            else if (!User.IsInRole("Admin") && User.IsInRole("Company"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var companyId = await GetCompanyIdForUserAsync(userId);
                if (companyId is null)
                {
                    return NotFound();
                }

                quotations = quotations.Where(quotation =>
                    quotation.Request.CompanyId == companyId.Value);
            }

            var result = await quotations
                .Where(quotation => quotation.QuotationId == id)
                .Select(QuotationProjection)
                .FirstOrDefaultAsync();

            return result is null ? NotFound() : Ok(result);
        }

        [HttpGet("~/api/ManufacturingRequests/{requestId:int}/quotations")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<QuotationDto>>> GetQuotationsForRequest(int requestId)
        {
            var request = await _context.ManufacturingRequests
                .FirstOrDefaultAsync(item => item.RequestId == requestId);

            if (request is null)
            {
                return NotFound();
            }

            var quotations = _context.Quotations
                .Where(quotation => quotation.RequestId == requestId);

            if (!User.IsInRole("Admin") && User.IsInRole("Factory"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var factoryId = await GetFactoryIdForUserAsync(userId);
                if (factoryId is null)
                {
                    return Ok(Array.Empty<QuotationDto>());
                }

                quotations = quotations.Where(quotation => quotation.FactoryId == factoryId.Value);
            }
            else if (!User.IsInRole("Admin") && User.IsInRole("Company"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var companyId = await GetCompanyIdForUserAsync(userId);
                if (companyId is null || request.CompanyId != companyId.Value)
                {
                    return NotFound();
                }
            }

            var results = await quotations
                .Select(QuotationProjection)
                .ToListAsync();

            return Ok(results);
        }

        [HttpPost]
        [Authorize(Roles = "Factory")]
        public async Task<ActionResult<QuotationDto>> CreateQuotation(
            CreateQuotationDto createQuotationDto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var factory = await _context.Factories
                .FirstOrDefaultAsync(item => item.UserId == userId);

            if (factory is null || factory.VerificationStatus != "Verified")
            {
                return Forbid();
            }

            if (!HasAtMostTwoDecimalPlaces(createQuotationDto.Price))
            {
                return BadRequest("Price can have no more than two decimal places.");
            }

            var request = await _context.ManufacturingRequests
                .Include(item => item.Company)
                .FirstOrDefaultAsync(item => item.RequestId == createQuotationDto.RequestId);

            if (request is null)
            {
                return NotFound("The manufacturing request was not found.");
            }

            if (request.Status != "Open")
            {
                return Conflict("Quotations can only be submitted for Open requests.");
            }

            if (await _context.Orders.AnyAsync(order => order.RequestId == request.RequestId))
            {
                return Conflict("This request already has an order and cannot receive quotations.");
            }

            if (await _context.Quotations.AnyAsync(quotation =>
                    quotation.RequestId == request.RequestId && quotation.FactoryId == factory.FactoryId))
            {
                return Conflict("This factory has already submitted a quotation for this request.");
            }

            var quotation = new Quotation
            {
                RequestId = request.RequestId,
                FactoryId = factory.FactoryId,
                Price = createQuotationDto.Price,
                DeliveryDays = createQuotationDto.DeliveryDays,
                Notes = NormalizeOptional(createQuotationDto.Notes),
                Status = "Pending"
            };

            _context.Quotations.Add(quotation);
            _notificationService.Stage(
                request.Company.UserId,
                "New quotation",
                $"Factory {factory.FactoryName} submitted a quotation for request {request.RequestId} ({request.ProductName}).");

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("This factory has already submitted a quotation for this request.");
            }

            var result = await _context.Quotations
                .Where(item => item.QuotationId == quotation.QuotationId)
                .Select(QuotationProjection)
                .SingleAsync();

            return CreatedAtAction(
                nameof(GetQuotationById),
                new { id = quotation.QuotationId },
                result);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Factory")]
        public async Task<ActionResult<QuotationDto>> UpdateQuotation(
            int id,
            UpdateQuotationDto updateQuotationDto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var factory = await _context.Factories
                .FirstOrDefaultAsync(item => item.UserId == userId);
            if (factory is null || factory.VerificationStatus != "Verified")
            {
                return Forbid();
            }

            var factoryId = factory.FactoryId;

            if (!HasAtMostTwoDecimalPlaces(updateQuotationDto.Price))
            {
                return BadRequest("Price can have no more than two decimal places.");
            }

            var quotation = await _context.Quotations
                .FirstOrDefaultAsync(item => item.QuotationId == id);

            if (quotation is null)
            {
                return NotFound();
            }

            if (quotation.FactoryId != factoryId)
            {
                return Forbid();
            }

            if (quotation.Status != "Pending")
            {
                return Conflict("Only Pending quotations can be updated.");
            }

            var request = await _context.ManufacturingRequests
                .FirstOrDefaultAsync(item => item.RequestId == quotation.RequestId);

            if (request is null)
            {
                return NotFound();
            }

            if (request.Status != "Open" ||
                await _context.Orders.AnyAsync(order => order.RequestId == request.RequestId))
            {
                return Conflict("A quotation can only be updated while its request is Open and has no order.");
            }

            quotation.Price = updateQuotationDto.Price;
            quotation.DeliveryDays = updateQuotationDto.DeliveryDays;
            quotation.Notes = NormalizeOptional(updateQuotationDto.Notes);

            await _context.SaveChangesAsync();

            var result = await _context.Quotations
                .Where(item => item.QuotationId == id)
                .Select(QuotationProjection)
                .SingleAsync();

            return Ok(result);
        }

        private Task<int?> GetFactoryIdForUserAsync(int userId)
        {
            return _context.Factories
                .Where(factory => factory.UserId == userId)
                .Select(factory => (int?)factory.FactoryId)
                .FirstOrDefaultAsync();
        }

        private Task<int?> GetCompanyIdForUserAsync(int userId)
        {
            return _context.Companies
                .Where(company => company.UserId == userId)
                .Select(company => (int?)company.CompanyId)
                .FirstOrDefaultAsync();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
        }

        private static bool HasAtMostTwoDecimalPlaces(decimal value)
        {
            return decimal.Round(value, 2) == value;
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        {
            return exception.InnerException is SqlException sqlException &&
                   (sqlException.Number == 2601 || sqlException.Number == 2627);
        }
    }
}
