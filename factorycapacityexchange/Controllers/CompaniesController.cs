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
    public class CompaniesController : ControllerBase
    {
        private readonly FactoryDbContext _context;

        public CompaniesController(FactoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<CompanyDto>>> GetCompanies()
        {
            var companies = await _context.Companies
                .Select(company => ToCompanyDto(company))
                .ToListAsync();

            return Ok(companies);
        }

        [HttpGet("me")]
        [Authorize(Roles = "Company")]
        public async Task<ActionResult<CompanyDto>> GetMyCompany()
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var company = await _context.Companies
                .Where(item => item.UserId == userId)
                .Select(item => ToCompanyDto(item))
                .FirstOrDefaultAsync();

            return company is null ? NotFound() : Ok(company);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Company")]
        public async Task<ActionResult<CompanyDto>> GetCompanyById(int id)
        {
            var company = await _context.Companies.FindAsync(id);

            if (company is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") &&
                (!TryGetCurrentUserId(out var userId) || company.UserId != userId))
            {
                return Forbid();
            }

            return Ok(ToCompanyDto(company));
        }

        [HttpPost]
        [Authorize(Roles = "Company")]
        public async Task<ActionResult<CompanyDto>> CreateCompany(CreateCompanyDto createCompanyDto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var userIsCompany = await _context.Users
                .AnyAsync(user => user.UserId == userId && user.Role == "Company");

            if (!userIsCompany)
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(createCompanyDto.CompanyName))
            {
                return BadRequest("CompanyName is required.");
            }

            if (await _context.Companies.AnyAsync(company => company.UserId == userId))
            {
                return Conflict("This user already has a company profile.");
            }

            var company = new Company
            {
                UserId = userId,
                CompanyName = createCompanyDto.CompanyName.Trim(),
                City = NormalizeOptional(createCompanyDto.City),
                Address = NormalizeOptional(createCompanyDto.Address),
                Description = NormalizeOptional(createCompanyDto.Description)
            };

            _context.Companies.Add(company);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("This user already has a company profile.");
            }

            return CreatedAtAction(
                nameof(GetCompanyById),
                new { id = company.CompanyId },
                ToCompanyDto(company));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,Company")]
        public async Task<ActionResult<CompanyDto>> UpdateCompany(
            int id,
            UpdateCompanyDto updateCompanyDto)
        {
            var company = await _context.Companies.FindAsync(id);

            if (company is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") &&
                (!TryGetCurrentUserId(out var userId) || company.UserId != userId))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(updateCompanyDto.CompanyName))
            {
                return BadRequest("CompanyName is required.");
            }

            company.CompanyName = updateCompanyDto.CompanyName.Trim();
            company.City = NormalizeOptional(updateCompanyDto.City);
            company.Address = NormalizeOptional(updateCompanyDto.Address);
            company.Description = NormalizeOptional(updateCompanyDto.Description);

            await _context.SaveChangesAsync();

            return Ok(ToCompanyDto(company));
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCompany(int id)
        {
            var company = await _context.Companies.FindAsync(id);

            if (company is null)
            {
                return NotFound();
            }

            var hasRelatedRecords =
                await _context.ManufacturingRequests.AnyAsync(item => item.CompanyId == id) ||
                await _context.Orders.AnyAsync(item => item.CompanyId == id) ||
                await _context.Ratings.AnyAsync(item => item.CompanyId == id);

            if (hasRelatedRecords)
            {
                return Conflict("The company cannot be deleted while related records exist.");
            }

            _context.Companies.Remove(company);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
            {
                return Conflict("The company cannot be deleted while related records exist.");
            }

            return NoContent();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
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

        private static bool IsForeignKeyViolation(DbUpdateException exception)
        {
            return exception.InnerException is SqlException sqlException &&
                   sqlException.Number == 547;
        }

        private static CompanyDto ToCompanyDto(Company company)
        {
            return new CompanyDto
            {
                CompanyId = company.CompanyId,
                UserId = company.UserId,
                CompanyName = company.CompanyName,
                City = company.City,
                Address = company.Address,
                Description = company.Description
            };
        }
    }
}
