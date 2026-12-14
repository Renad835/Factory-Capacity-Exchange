using System.ComponentModel.DataAnnotations;
namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class FactoryQuotationFormViewModel : IValidatableObject
{
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Delivery days must be greater than zero.")]
    public int DeliveryDays { get; set; }
    [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }
    public string? Message { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Price > 0 && decimal.Round(Price, 2) != Price)
            yield return new ValidationResult("Price can have at most two decimal places.", [nameof(Price)]);
    }
}
