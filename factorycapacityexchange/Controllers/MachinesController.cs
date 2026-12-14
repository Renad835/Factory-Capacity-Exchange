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
    public class MachinesController : ControllerBase
    {
        private static readonly Expression<Func<Machine, MachineDto>> MachineProjection = machine => new MachineDto
        {
            MachineId = machine.MachineId,
            FactoryId = machine.FactoryId,
            FactoryName = machine.Factory.FactoryName,
            MachineCode = machine.MachineCode,
            MachineName = machine.MachineName,
            MachineType = machine.MachineType,
            Capacity = machine.Capacity,
            Manufacturer = machine.Manufacturer,
            InstallationYear = machine.InstallationYear,
            HealthScore = machine.HealthScore
        };

        private readonly FactoryDbContext _context;

        public MachinesController(FactoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Factory")]
        public async Task<ActionResult<IEnumerable<MachineDto>>> GetMachines()
        {
            var machines = _context.Machines.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var factoryId = await GetFactoryIdForUserAsync(userId);
                if (factoryId is null)
                {
                    return Forbid();
                }

                machines = machines.Where(machine => machine.FactoryId == factoryId.Value);
            }

            var results = await machines
                .Select(MachineProjection)
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Factory")]
        public async Task<ActionResult<MachineDto>> GetMachineById(int id)
        {
            var machine = await _context.Machines
                .FirstOrDefaultAsync(item => item.MachineId == id);

            if (machine is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") &&
                (!TryGetCurrentUserId(out var userId) ||
                 await GetFactoryIdForUserAsync(userId) != machine.FactoryId))
            {
                return Forbid();
            }

            var result = await _context.Machines
                .Where(item => item.MachineId == id)
                .Select(MachineProjection)
                .SingleAsync();

            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "Factory")]
        public async Task<ActionResult<MachineDto>> CreateMachine(CreateMachineDto createMachineDto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var factoryId = await GetFactoryIdForUserAsync(userId);
            if (factoryId is null)
            {
                return Forbid();
            }

            if (!await IsVerifiedFactoryForUserAsync(userId))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(createMachineDto.MachineCode) ||
                string.IsNullOrWhiteSpace(createMachineDto.MachineName))
            {
                return BadRequest("MachineCode and MachineName are required.");
            }

            if (!await IsValidOptionalFields(
                    createMachineDto.MachineType,
                    createMachineDto.Capacity,
                    createMachineDto.InstallationYear))
            {
                return BadRequest("MachineType, Capacity, or InstallationYear is invalid.");
            }

            var machineCode = createMachineDto.MachineCode.Trim();
            if (await _context.Machines.AnyAsync(machine => machine.MachineCode == machineCode))
            {
                return Conflict("A machine with this MachineCode already exists.");
            }

            var machine = new Machine
            {
                FactoryId = factoryId.Value,
                MachineCode = machineCode,
                MachineName = createMachineDto.MachineName.Trim(),
                MachineType = NormalizeOptional(createMachineDto.MachineType),
                Capacity = createMachineDto.Capacity,
                Manufacturer = NormalizeOptional(createMachineDto.Manufacturer),
                InstallationYear = createMachineDto.InstallationYear
            };

            _context.Machines.Add(machine);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("A machine with this MachineCode already exists.");
            }

            var result = await _context.Machines
                .Where(item => item.MachineId == machine.MachineId)
                .Select(MachineProjection)
                .SingleAsync();

            return CreatedAtAction(nameof(GetMachineById), new { id = machine.MachineId }, result);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,Factory")]
        public async Task<ActionResult<MachineDto>> UpdateMachine(
            int id,
            UpdateMachineDto updateMachineDto)
        {
            var machine = await _context.Machines
                .FirstOrDefaultAsync(item => item.MachineId == id);

            if (machine is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && !await CanManageFactoryMachinesAsync(machine.FactoryId))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(updateMachineDto.MachineCode) ||
                string.IsNullOrWhiteSpace(updateMachineDto.MachineName))
            {
                return BadRequest("MachineCode and MachineName are required.");
            }

            if (!await IsValidOptionalFields(
                    updateMachineDto.MachineType,
                    updateMachineDto.Capacity,
                    updateMachineDto.InstallationYear))
            {
                return BadRequest("MachineType, Capacity, or InstallationYear is invalid.");
            }

            var machineCode = updateMachineDto.MachineCode.Trim();
            if (await _context.Machines.AnyAsync(existingMachine =>
                    existingMachine.MachineId != id && existingMachine.MachineCode == machineCode))
            {
                return Conflict("A machine with this MachineCode already exists.");
            }

            machine.MachineCode = machineCode;
            machine.MachineName = updateMachineDto.MachineName.Trim();
            machine.MachineType = NormalizeOptional(updateMachineDto.MachineType);
            machine.Capacity = updateMachineDto.Capacity;
            machine.Manufacturer = NormalizeOptional(updateMachineDto.Manufacturer);
            machine.InstallationYear = updateMachineDto.InstallationYear;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return Conflict("A machine with this MachineCode already exists.");
            }

            var result = await _context.Machines
                .Where(item => item.MachineId == id)
                .Select(MachineProjection)
                .SingleAsync();

            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin,Factory")]
        public async Task<IActionResult> DeleteMachine(int id)
        {
            var machine = await _context.Machines
                .FirstOrDefaultAsync(item => item.MachineId == id);

            if (machine is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && !await CanManageFactoryMachinesAsync(machine.FactoryId))
            {
                return Forbid();
            }

            if (await _context.MachineAvailabilities.AnyAsync(item => item.MachineId == id))
            {
                return Conflict("The machine cannot be deleted while availability records exist.");
            }

            _context.Machines.Remove(machine);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
            {
                return Conflict("The machine cannot be deleted while related records exist.");
            }

            return NoContent();
        }

        private async Task<bool> IsValidOptionalFields(
            string? machineType,
            decimal? capacity,
            int? installationYear)
        {
            if (capacity.HasValue &&
                (capacity.Value <= 0 || decimal.Round(capacity.Value, 2) != capacity.Value))
            {
                return false;
            }

            if (installationYear.HasValue &&
                (installationYear.Value < 1900 || installationYear.Value > DateTime.UtcNow.Year))
            {
                return false;
            }

            var normalizedMachineType = NormalizeOptional(machineType);
            return normalizedMachineType is null ||
                   await _context.MachineTypeCategories.AnyAsync(item =>
                       item.MachineType == normalizedMachineType);
        }

        private Task<int?> GetFactoryIdForUserAsync(int userId)
        {
            return _context.Factories
                .Where(factory => factory.UserId == userId)
                .Select(factory => (int?)factory.FactoryId)
                .FirstOrDefaultAsync();
        }

        private Task<bool> IsVerifiedFactoryForUserAsync(int userId)
        {
            return _context.Factories.AnyAsync(factory =>
                factory.UserId == userId && factory.VerificationStatus == "Verified");
        }

        private async Task<bool> CanManageFactoryMachinesAsync(int factoryId)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return false;
            }

            return await _context.Factories.AnyAsync(factory =>
                factory.FactoryId == factoryId &&
                factory.UserId == userId &&
                factory.VerificationStatus == "Verified");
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
