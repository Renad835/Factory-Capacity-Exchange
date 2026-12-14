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
    public class ManufacturingCategoriesController : ControllerBase
    {
        private readonly FactoryDbContext _context;

        public ManufacturingCategoriesController(FactoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<ManufacturingCategoryDto>>> GetCategories()
        {
            var categories = await _context.ManufacturingCategories
                .OrderBy(category => category.CategoryName)
                .Select(category => ToDto(category))
                .ToListAsync();

            return Ok(categories);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<ManufacturingCategoryDto>> GetCategoryById(int id)
        {
            var category = await _context.ManufacturingCategories
                .Where(item => item.CategoryId == id)
                .Select(item => ToDto(item))
                .FirstOrDefaultAsync();

            return category is null ? NotFound() : Ok(category);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ManufacturingCategoryDto>> CreateCategory(
            CreateManufacturingCategoryDto createDto)
        {
            if (string.IsNullOrWhiteSpace(createDto.CategoryName))
            {
                return BadRequest("CategoryName is required and cannot be whitespace.");
            }

            var categoryName = createDto.CategoryName.Trim();

            if (await _context.ManufacturingCategories
                    .AnyAsync(category => category.CategoryName == categoryName))
            {
                return Conflict("A category with this CategoryName already exists.");
            }

            var category = new ManufacturingCategory
            {
                CategoryName = categoryName,
                Description = NormalizeOptional(createDto.Description)
            };

            _context.ManufacturingCategories.Add(category);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("A category with this CategoryName already exists.");
            }

            return CreatedAtAction(
                nameof(GetCategoryById),
                new { id = category.CategoryId },
                ToDto(category));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ManufacturingCategoryDto>> UpdateCategory(
            int id,
            UpdateManufacturingCategoryDto updateDto)
        {
            var category = await _context.ManufacturingCategories
                .FirstOrDefaultAsync(item => item.CategoryId == id);

            if (category is null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(updateDto.CategoryName))
            {
                return BadRequest("CategoryName is required and cannot be whitespace.");
            }

            var categoryName = updateDto.CategoryName.Trim();

            if (await _context.ManufacturingCategories.AnyAsync(item =>
                    item.CategoryId != id && item.CategoryName == categoryName))
            {
                return Conflict("A category with this CategoryName already exists.");
            }

            category.CategoryName = categoryName;
            category.Description = NormalizeOptional(updateDto.Description);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("A category with this CategoryName already exists.");
            }

            return Ok(ToDto(category));
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.ManufacturingCategories
                .FirstOrDefaultAsync(item => item.CategoryId == id);

            if (category is null)
            {
                return NotFound();
            }

            var hasRelatedRecords =
                await _context.ManufacturingRequests.AnyAsync(item => item.CategoryId == id) ||
                await _context.MachineTypeCategories.AnyAsync(item => item.CategoryId == id) ||
                await _context.ManufacturingCategories
                    .Where(item => item.CategoryId == id)
                    .SelectMany(item => item.Factories)
                    .AnyAsync();

            if (hasRelatedRecords)
            {
                return Conflict("The category cannot be deleted while related records exist.");
            }

            _context.ManufacturingCategories.Remove(category);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
            {
                return Conflict("The category cannot be deleted while related records exist.");
            }

            return NoContent();
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        {
            return exception.GetBaseException() is SqlException sqlException &&
                   (sqlException.Number == 2601 || sqlException.Number == 2627);
        }

        private static bool IsForeignKeyViolation(DbUpdateException exception)
        {
            return exception.GetBaseException() is SqlException sqlException &&
                   sqlException.Number == 547;
        }

        private static ManufacturingCategoryDto ToDto(ManufacturingCategory category)
        {
            return new ManufacturingCategoryDto
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                Description = category.Description
            };
        }
    }
}
