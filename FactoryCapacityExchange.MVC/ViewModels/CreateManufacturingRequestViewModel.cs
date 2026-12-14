using System.ComponentModel.DataAnnotations;

namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class CreateManufacturingRequestViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Choose a manufacturing category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a valid category.")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(150, ErrorMessage = "Product name cannot exceed 150 characters.")]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
    public int Quantity { get; set; }

    [StringLength(100, ErrorMessage = "Material cannot exceed 100 characters.")]
    public string? Material { get; set; }

    public DateOnly Deadline { get; set; }

    public List<ManufacturingCategoryViewModel> Categories { get; set; } = new();
    public string? Message { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Deadline <= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            yield return new ValidationResult(
                "Deadline must be a future date.",
                [nameof(Deadline)]);
        }
    }
}
