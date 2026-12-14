using System.ComponentModel.DataAnnotations;
namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class MachineFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Machine code is required.")]
    [StringLength(20, ErrorMessage = "Machine code cannot exceed 20 characters.")]
    public string MachineCode { get; set; } = string.Empty;
    [Required(ErrorMessage = "Machine name is required.")]
    [StringLength(150, ErrorMessage = "Machine name cannot exceed 150 characters.")]
    public string MachineName { get; set; } = string.Empty;
    [StringLength(100, ErrorMessage = "Machine type cannot exceed 100 characters.")]
    public string? MachineType { get; set; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ErrorMessage = "Capacity must be greater than zero.")]
    public decimal? Capacity { get; set; }
    [StringLength(100, ErrorMessage = "Manufacturer cannot exceed 100 characters.")]
    public string? Manufacturer { get; set; }
    [Range(1900, 9999, ErrorMessage = "Installation year must be 1900 or later.")]
    public int? InstallationYear { get; set; }
    public List<MachineTypeCategoryViewModel> MachineTypes { get; set; } = new();
    public string? Message { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Capacity.HasValue && decimal.Round(Capacity.Value, 2) != Capacity.Value)
            yield return new ValidationResult("Capacity can have at most two decimal places.", [nameof(Capacity)]);
        if (InstallationYear.HasValue && InstallationYear.Value > DateTime.UtcNow.Year)
            yield return new ValidationResult("Installation year cannot be in the future.", [nameof(InstallationYear)]);
    }
}
