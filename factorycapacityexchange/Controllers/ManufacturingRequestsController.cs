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
    public class ManufacturingRequestsController : ControllerBase
    {
        private static readonly Expression<Func<ManufacturingRequest, ManufacturingRequestDto>>
            RequestProjection = request => new ManufacturingRequestDto
            {
                RequestId = request.RequestId,
                CompanyId = request.CompanyId,
                CompanyName = request.Company.CompanyName,
                CategoryId = request.CategoryId,
                CategoryName = request.Category.CategoryName,
                ProductName = request.ProductName,
                Description = request.Description,
                Quantity = request.Quantity,
                Material = request.Material,
                Deadline = request.Deadline,
                Status = request.Status,
                CreatedAt = request.CreatedAt
            };

        private readonly FactoryDbContext _context;

        public ManufacturingRequestsController(FactoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<ManufacturingRequestDto>>> GetRequests()
        {
            var requests = _context.ManufacturingRequests.AsQueryable();

            if (!User.IsInRole("Admin") && User.IsInRole("Company"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var companyId = await GetCompanyIdForUserAsync(userId);
                if (companyId is null)
                {
                    return Ok(Array.Empty<ManufacturingRequestDto>());
                }

                requests = requests.Where(request => request.CompanyId == companyId.Value);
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
                    return Ok(Array.Empty<ManufacturingRequestDto>());
                }

                requests = GetRequestsEligibleForFactory(requests, factoryId.Value);
            }

            var results = await requests
                .Select(RequestProjection)
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("me")]
        [Authorize(Roles = "Company")]
        public async Task<ActionResult<IEnumerable<ManufacturingRequestDto>>> GetMyRequests()
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var companyId = await GetCompanyIdForUserAsync(userId);
            if (companyId is null)
            {
                return Ok(Array.Empty<ManufacturingRequestDto>());
            }

            var requests = await _context.ManufacturingRequests
                .Where(request => request.CompanyId == companyId.Value)
                .Select(RequestProjection)
                .ToListAsync();

            return Ok(requests);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<ManufacturingRequestDto>> GetRequestById(int id)
        {
            var requests = _context.ManufacturingRequests.AsQueryable();

            if (!User.IsInRole("Admin") && User.IsInRole("Company"))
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

                requests = requests.Where(request => request.CompanyId == companyId.Value);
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
                    return NotFound();
                }

                requests = GetRequestsEligibleForFactory(requests, factoryId.Value);
            }

            var requestDto = await requests
                .Where(request => request.RequestId == id)
                .Select(RequestProjection)
                .FirstOrDefaultAsync();

            return requestDto is null ? NotFound() : Ok(requestDto);
        }

        [HttpPost]
        [Authorize(Roles = "Company")]
        public async Task<ActionResult<ManufacturingRequestDto>> CreateRequest(
            CreateManufacturingRequestDto createRequestDto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var companyId = await GetCompanyIdForUserAsync(userId);
            if (companyId is null)
            {
                return Conflict("Create a company profile before submitting a request.");
            }

            if (!await _context.ManufacturingCategories
                    .AnyAsync(category => category.CategoryId == createRequestDto.CategoryId))
            {
                return BadRequest("CategoryId must refer to an existing category.");
            }

            if (!IsFutureDeadline(createRequestDto.Deadline))
            {
                return BadRequest("Deadline must be a future date.");
            }

            var request = new ManufacturingRequest
            {
                CompanyId = companyId.Value,
                CategoryId = createRequestDto.CategoryId,
                ProductName = createRequestDto.ProductName.Trim(),
                Description = NormalizeOptional(createRequestDto.Description),
                Quantity = createRequestDto.Quantity,
                Material = NormalizeOptional(createRequestDto.Material),
                Deadline = createRequestDto.Deadline,
                Status = "Open"
            };

            _context.ManufacturingRequests.Add(request);
            await _context.SaveChangesAsync();

            var result = await _context.ManufacturingRequests
                .Where(item => item.RequestId == request.RequestId)
                .Select(RequestProjection)
                .SingleAsync();

            return CreatedAtAction(
                nameof(GetRequestById),
                new { id = request.RequestId },
                result);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Company")]
        public async Task<ActionResult<ManufacturingRequestDto>> UpdateRequest(
            int id,
            UpdateManufacturingRequestDto updateRequestDto)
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

            var request = await _context.ManufacturingRequests
                .FirstOrDefaultAsync(item => item.RequestId == id);

            if (request is null)
            {
                return NotFound();
            }

            if (request.CompanyId != companyId.Value)
            {
                return Forbid();
            }

            if (request.Status != "Open")
            {
                return Conflict("Only Open requests can be updated.");
            }

            var hasQuotations = await _context.Quotations
                .AnyAsync(quotation => quotation.RequestId == id);
            var hasOrder = await _context.Orders
                .AnyAsync(order => order.RequestId == id);

            if (hasQuotations || hasOrder)
            {
                return Conflict("Request details cannot be changed after quotations or an order exist.");
            }

            if (!await _context.ManufacturingCategories
                    .AnyAsync(category => category.CategoryId == updateRequestDto.CategoryId))
            {
                return BadRequest("CategoryId must refer to an existing category.");
            }

            if (!IsFutureDeadline(updateRequestDto.Deadline))
            {
                return BadRequest("Deadline must be a future date.");
            }

            request.CategoryId = updateRequestDto.CategoryId;
            request.ProductName = updateRequestDto.ProductName.Trim();
            request.Description = NormalizeOptional(updateRequestDto.Description);
            request.Quantity = updateRequestDto.Quantity;
            request.Material = NormalizeOptional(updateRequestDto.Material);
            request.Deadline = updateRequestDto.Deadline;

            await _context.SaveChangesAsync();

            var result = await _context.ManufacturingRequests
                .Where(item => item.RequestId == id)
                .Select(RequestProjection)
                .SingleAsync();

            return Ok(result);
        }

        [HttpPatch("{id:int}/cancel")]
        [Authorize(Roles = "Company")]
        public async Task<ActionResult<ManufacturingRequestDto>> CancelRequest(int id)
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

            var request = await _context.ManufacturingRequests
                .FirstOrDefaultAsync(item => item.RequestId == id);

            if (request is null)
            {
                return NotFound();
            }

            if (request.CompanyId != companyId.Value)
            {
                return Forbid();
            }

            if (request.Status != "Open")
            {
                return Conflict("Only Open requests can be cancelled.");
            }

            var affectedRows = await _context.ManufacturingRequests
                .Where(item => item.RequestId == id &&
                               item.CompanyId == companyId.Value &&
                               item.Status == "Open" &&
                               !_context.Orders.Any(order => order.RequestId == id))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Status, "Cancelled"));

            if (affectedRows != 1)
            {
                return Conflict("The request is no longer Open or already has an Order.");
            }

            var result = await _context.ManufacturingRequests
                .Where(item => item.RequestId == id)
                .Select(RequestProjection)
                .SingleAsync();

            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteRequest(int id)
        {
            var request = await _context.ManufacturingRequests
                .FirstOrDefaultAsync(item => item.RequestId == id);

            if (request is null)
            {
                return NotFound();
            }

            var hasRelatedRecords =
                await _context.Quotations.AnyAsync(quotation => quotation.RequestId == id) ||
                await _context.Orders.AnyAsync(order => order.RequestId == id) ||
                await _context.RequestFiles.AnyAsync(file => file.RequestId == id);

            if (hasRelatedRecords)
            {
                return Conflict("The request cannot be deleted while quotations, an order, or files exist.");
            }

            _context.ManufacturingRequests.Remove(request);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
            {
                return Conflict("The request cannot be deleted while related records exist.");
            }

            return NoContent();
        }

        private IQueryable<ManufacturingRequest> GetRequestsEligibleForFactory(
            IQueryable<ManufacturingRequest> requests,
            int factoryId)
        {
            return requests.Where(request =>
                request.Status == "Open" &&
                !_context.Orders.Any(order => order.RequestId == request.RequestId) &&
                !_context.Quotations.Any(quotation =>
                    quotation.RequestId == request.RequestId && quotation.FactoryId == factoryId));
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

        private static bool IsFutureDeadline(DateOnly deadline)
        {
            return deadline > DateOnly.FromDateTime(DateTime.UtcNow);
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool IsForeignKeyViolation(DbUpdateException exception)
        {
            return exception.InnerException is SqlException sqlException &&
                   sqlException.Number == 547;
        }
    }
}
