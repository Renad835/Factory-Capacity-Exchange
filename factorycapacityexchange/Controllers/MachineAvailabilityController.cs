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
    [Route("api/Machines/{machineId:int}/availability")]
    [Authorize(Roles = "Admin,Factory")]
    public class MachineAvailabilityController : ControllerBase
    {
        private readonly FactoryDbContext _context;

        public MachineAvailabilityController(FactoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<MachineAvailabilityDto>>> GetAvailability(int machineId)
        {
            var machine = await _context.Machines
                .FirstOrDefaultAsync(item => item.MachineId == machineId);

            if (machine is null)
            {
                return NotFound();
            }

            if (!await CanAccessMachineAsync(machine))
            {
                return Forbid();
            }

            var availability = await _context.MachineAvailabilities
                .Where(item => item.MachineId == machineId)
                .OrderBy(item => item.StartDate)
                .ThenBy(item => item.AvailabilityId)
                .Select(ToDtoExpression())
                .ToListAsync();

            return Ok(availability);
        }

        [HttpPost]
        public async Task<ActionResult<MachineAvailabilityDto>> CreateAvailability(
            int machineId,
            CreateMachineAvailabilityDto createDto)
        {
            var machine = await _context.Machines
                .FirstOrDefaultAsync(item => item.MachineId == machineId);

            if (machine is null)
            {
                return NotFound();
            }

            if (!await CanAccessMachineAsync(machine))
            {
                return Forbid();
            }

            if (!await CanManageMachineAsync(machine))
            {
                return Forbid();
            }

            var validationError = ValidateDatesAndValues(
                createDto.StartDate,
                createDto.EndDate,
                createDto.AvailableHours,
                createDto.PricePerHour,
                requireStartDateTodayOrLater: true);

            if (validationError is not null)
            {
                return BadRequest(validationError);
            }

            if (await HasOverlappingAvailabilityAsync(
                    machineId,
                    createDto.StartDate,
                    createDto.EndDate))
            {
                return Conflict("This availability period overlaps an existing period for the machine.");
            }

            var availability = new MachineAvailability
            {
                MachineId = machineId,
                StartDate = createDto.StartDate,
                EndDate = createDto.EndDate,
                AvailableHours = createDto.AvailableHours,
                PricePerHour = createDto.PricePerHour
            };

            _context.MachineAvailabilities.Add(availability);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
            {
                return Conflict("The machine is no longer available for scheduling.");
            }

            var result = ToDto(availability);
            return CreatedAtAction(
                nameof(GetAvailability),
                new { machineId },
                result);
        }

        [HttpPut("{availabilityId:int}")]
        public async Task<ActionResult<MachineAvailabilityDto>> UpdateAvailability(
            int machineId,
            int availabilityId,
            UpdateMachineAvailabilityDto updateDto)
        {
            var machine = await _context.Machines
                .FirstOrDefaultAsync(item => item.MachineId == machineId);

            if (machine is null)
            {
                return NotFound();
            }

            if (!await CanAccessMachineAsync(machine))
            {
                return Forbid();
            }

            if (!await CanManageMachineAsync(machine))
            {
                return Forbid();
            }

            var availability = await _context.MachineAvailabilities
                .FirstOrDefaultAsync(item =>
                    item.AvailabilityId == availabilityId && item.MachineId == machineId);

            if (availability is null)
            {
                return NotFound();
            }

            var validationError = ValidateDatesAndValues(
                updateDto.StartDate,
                updateDto.EndDate,
                updateDto.AvailableHours,
                updateDto.PricePerHour,
                requireStartDateTodayOrLater: false);

            if (validationError is not null)
            {
                return BadRequest(validationError);
            }

            if (await HasOverlappingAvailabilityAsync(
                    machineId,
                    updateDto.StartDate,
                    updateDto.EndDate,
                    availabilityId))
            {
                return Conflict("This availability period overlaps another period for the machine.");
            }

            availability.StartDate = updateDto.StartDate;
            availability.EndDate = updateDto.EndDate;
            availability.AvailableHours = updateDto.AvailableHours;
            availability.PricePerHour = updateDto.PricePerHour;

            await _context.SaveChangesAsync();

            return Ok(ToDto(availability));
        }

        [HttpDelete("{availabilityId:int}")]
        public async Task<IActionResult> DeleteAvailability(int machineId, int availabilityId)
        {
            var machine = await _context.Machines
                .FirstOrDefaultAsync(item => item.MachineId == machineId);

            if (machine is null)
            {
                return NotFound();
            }

            if (!await CanAccessMachineAsync(machine))
            {
                return Forbid();
            }

            if (!await CanManageMachineAsync(machine))
            {
                return Forbid();
            }

            var availability = await _context.MachineAvailabilities
                .FirstOrDefaultAsync(item =>
                    item.AvailabilityId == availabilityId && item.MachineId == machineId);

            if (availability is null)
            {
                return NotFound();
            }

            _context.MachineAvailabilities.Remove(availability);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
            {
                return Conflict("This availability record is referenced by another record and cannot be deleted.");
            }

            return NoContent();
        }

        private async Task<bool> CanAccessMachineAsync(Machine machine)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            if (!TryGetCurrentUserId(out var userId))
            {
                return false;
            }

            var factoryId = await _context.Factories
                .Where(factory => factory.UserId == userId)
                .Select(factory => (int?)factory.FactoryId)
                .FirstOrDefaultAsync();

            return factoryId == machine.FactoryId;
        }

        private async Task<bool> CanManageMachineAsync(Machine machine)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            if (!TryGetCurrentUserId(out var userId))
            {
                return false;
            }

            return await _context.Factories.AnyAsync(factory =>
                factory.UserId == userId &&
                factory.FactoryId == machine.FactoryId &&
                factory.VerificationStatus == "Verified");
        }

        private Task<bool> HasOverlappingAvailabilityAsync(
            int machineId,
            DateOnly startDate,
            DateOnly endDate,
            int? excludedAvailabilityId = null)
        {
            return _context.MachineAvailabilities.AnyAsync(item =>
                item.MachineId == machineId &&
                (!excludedAvailabilityId.HasValue || item.AvailabilityId != excludedAvailabilityId.Value) &&
                item.StartDate <= endDate &&
                item.EndDate >= startDate);
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
        }

        private static string? ValidateDatesAndValues(
            DateOnly startDate,
            DateOnly endDate,
            decimal availableHours,
            decimal pricePerHour,
            bool requireStartDateTodayOrLater)
        {
            if (startDate > endDate)
            {
                return "StartDate must be less than or equal to EndDate.";
            }

            if (requireStartDateTodayOrLater && startDate < DateOnly.FromDateTime(DateTime.Today))
            {
                return "StartDate must be today or later.";
            }

            if (availableHours <= 0 ||
                availableHours > 999999.99m ||
                decimal.Round(availableHours, 2) != availableHours)
            {
                return "AvailableHours must be greater than zero and fit decimal(8,2).";
            }

            if (pricePerHour <= 0 ||
                pricePerHour > 9999999999999999.99m ||
                decimal.Round(pricePerHour, 2) != pricePerHour)
            {
                return "PricePerHour must be greater than zero and fit decimal(18,2).";
            }

            return null;
        }

        private static MachineAvailabilityDto ToDto(MachineAvailability availability)
        {
            return new MachineAvailabilityDto
            {
                AvailabilityId = availability.AvailabilityId,
                MachineId = availability.MachineId,
                StartDate = availability.StartDate,
                EndDate = availability.EndDate,
                AvailableHours = availability.AvailableHours,
                PricePerHour = availability.PricePerHour
            };
        }

        private static System.Linq.Expressions.Expression<Func<MachineAvailability, MachineAvailabilityDto>>
            ToDtoExpression()
        {
            return availability => new MachineAvailabilityDto
            {
                AvailabilityId = availability.AvailabilityId,
                MachineId = availability.MachineId,
                StartDate = availability.StartDate,
                EndDate = availability.EndDate,
                AvailableHours = availability.AvailableHours,
                PricePerHour = availability.PricePerHour
            };
        }

        private static bool IsForeignKeyViolation(DbUpdateException exception)
        {
            return exception.GetBaseException() is SqlException sqlException &&
                   sqlException.Number == 547;
        }
    }
}
