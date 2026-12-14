using System.ComponentModel.DataAnnotations;
namespace FactoryCapacityExchange.MVC.ViewModels;
public abstract class MachineAvailabilityInputViewModel : IValidatableObject
{
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    [Range(typeof(decimal), "0.01", "999999.99", ErrorMessage = "Available hours must be greater than zero and fit decimal(8,2).")]
    public decimal AvailableHours { get; set; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ErrorMessage = "Price per hour must be greater than zero and fit decimal(18,2).")]
    public decimal PricePerHour { get; set; }
    public string? Message { get; set; }
    protected abstract bool RequireStartDateTodayOrLater { get; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate == default)
            yield return new ValidationResult("Start date is required.", [nameof(StartDate)]);
        if (EndDate == default)
            yield return new ValidationResult("End date is required.", [nameof(EndDate)]);
        if (StartDate > EndDate)
            yield return new ValidationResult("Start date must be on or before end date.", [nameof(StartDate), nameof(EndDate)]);
        if (RequireStartDateTodayOrLater && StartDate < DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Start date must be today or later.", [nameof(StartDate)]);
        if (AvailableHours <= 0 || AvailableHours > 999999.99m || decimal.Round(AvailableHours, 2) != AvailableHours)
            yield return new ValidationResult("Available hours must be positive, have at most two decimal places, and fit decimal(8,2).", [nameof(AvailableHours)]);
        if (PricePerHour <= 0 || PricePerHour > 9999999999999999.99m || decimal.Round(PricePerHour, 2) != PricePerHour)
            yield return new ValidationResult("Price per hour must be positive, have at most two decimal places, and fit decimal(18,2).", [nameof(PricePerHour)]);
    }
}
public sealed class CreateMachineAvailabilityViewModel : MachineAvailabilityInputViewModel
{
    protected override bool RequireStartDateTodayOrLater => true;
}
public sealed class UpdateMachineAvailabilityViewModel : MachineAvailabilityInputViewModel
{
    protected override bool RequireStartDateTodayOrLater => false;
}
