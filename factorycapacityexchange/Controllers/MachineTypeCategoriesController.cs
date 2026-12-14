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
    public class MachineTypeCategoriesController : ControllerBase
    {
        private static readonly Expression<Func<MachineTypeCategory, MachineTypeCategoryDto>>
            MachineTypeCategoryProjection = mapping => new MachineTypeCategoryDto
            {
                MachineType = mapping.MachineType,
                CategoryId = mapping.CategoryId,
                CategoryName = mapping.Category.CategoryName
            };

        private readonly FactoryDbContext _context;

        public MachineTypeCategoriesController(FactoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<MachineTypeCategoryDto>>> GetMachineTypeCategories()
        {
            var mappings = await _context.MachineTypeCategories
                .OrderBy(mapping => mapping.MachineType)
                .Select(MachineTypeCategoryProjection)
                .ToListAsync();

            return Ok(mappings);
        }

        [HttpGet("{machineType}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<MachineTypeCategoryDto>> GetMachineTypeCategory(string machineType)
        {
            var validationError = ValidateMachineType(machineType, out var normalizedMachineType);
            if (validationError is not null)
            {
                return BadRequest(validationError);
            }

            var mapping = await _context.MachineTypeCategories
                .Where(item => item.MachineType == normalizedMachineType)
                .Select(MachineTypeCategoryProjection)
                .FirstOrDefaultAsync();

            return mapping is null ? NotFound() : Ok(mapping);
        }

        [HttpGet("~/api/ManufacturingCategories/{categoryId:int}/machine-types")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<MachineTypeCategoryDto>>> GetMachineTypesByCategory(
            int categoryId)
        {
            var categoryExists = await _context.ManufacturingCategories
                .AnyAsync(category => category.CategoryId == categoryId);

            if (!categoryExists)
            {
                return NotFound("The manufacturing category was not found.");
            }

            var mappings = await _context.MachineTypeCategories
                .Where(mapping => mapping.CategoryId == categoryId)
                .OrderBy(mapping => mapping.MachineType)
                .Select(MachineTypeCategoryProjection)
                .ToListAsync();

            return Ok(mappings);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<MachineTypeCategoryDto>> CreateMachineTypeCategory(
            CreateMachineTypeCategoryDto createDto)
        {
            var validationError = ValidateMachineType(createDto.MachineType, out var machineType);
            if (validationError is not null)
            {
                return BadRequest(validationError);
            }

            if (!await _context.ManufacturingCategories
                    .AnyAsync(category => category.CategoryId == createDto.CategoryId))
            {
                return BadRequest("CategoryId must refer to an existing manufacturing category.");
            }

            if (await _context.MachineTypeCategories.AnyAsync(item => item.MachineType == machineType))
            {
                return Conflict("A mapping for this MachineType already exists.");
            }

            var mapping = new MachineTypeCategory
            {
                MachineType = machineType,
                CategoryId = createDto.CategoryId
            };

            _context.MachineTypeCategories.Add(mapping);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("A mapping for this MachineType already exists.");
            }

            var result = await _context.MachineTypeCategories
                .Where(item => item.MachineType == machineType)
                .Select(MachineTypeCategoryProjection)
                .SingleAsync();

            return CreatedAtAction(
                nameof(GetMachineTypeCategory),
                new { machineType },
                result);
        }

        [HttpPut("{machineType}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<MachineTypeCategoryDto>> UpdateMachineTypeCategory(
            string machineType,
            UpdateMachineTypeCategoryDto updateDto)
        {
            var validationError = ValidateMachineType(machineType, out var normalizedMachineType);
            if (validationError is not null)
            {
                return BadRequest(validationError);
            }

            var mapping = await _context.MachineTypeCategories
                .FirstOrDefaultAsync(item => item.MachineType == normalizedMachineType);

            if (mapping is null)
            {
                return NotFound();
            }

            if (!await _context.ManufacturingCategories
                    .AnyAsync(category => category.CategoryId == updateDto.CategoryId))
            {
                return BadRequest("CategoryId must refer to an existing manufacturing category.");
            }

            mapping.CategoryId = updateDto.CategoryId;
            await _context.SaveChangesAsync();

            var result = await _context.MachineTypeCategories
                .Where(item => item.MachineType == normalizedMachineType)
                .Select(MachineTypeCategoryProjection)
                .SingleAsync();

            return Ok(result);
        }

        [HttpDelete("{machineType}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteMachineTypeCategory(string machineType)
        {
            var validationError = ValidateMachineType(machineType, out var normalizedMachineType);
            if (validationError is not null)
            {
                return BadRequest(validationError);
            }

            var mapping = await _context.MachineTypeCategories
                .FirstOrDefaultAsync(item => item.MachineType == normalizedMachineType);

            if (mapping is null)
            {
                return NotFound();
            }

            if (await _context.Machines.AnyAsync(machine => machine.MachineType == normalizedMachineType))
            {
                return Conflict("This machine type is in use by one or more machines.");
            }

            _context.MachineTypeCategories.Remove(mapping);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
            {
                return Conflict("This machine type mapping is referenced and cannot be deleted.");
            }

            return NoContent();
        }

        private static string? ValidateMachineType(string? value, out string machineType)
        {
            machineType = value?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(machineType))
            {
                return "MachineType is required and cannot be whitespace.";
            }

            if (machineType.Length > 100)
            {
                return "MachineType cannot exceed 100 characters.";
            }

            return null;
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
    }
}
