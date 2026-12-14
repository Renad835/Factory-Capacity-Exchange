using System.ComponentModel.DataAnnotations;
namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class FactoryProfileFormViewModel
{
    [Required(ErrorMessage = "Factory name is required.")]
    [StringLength(150, ErrorMessage = "Factory name cannot exceed 150 characters.")]
    public string FactoryName { get; set; } = string.Empty;
    [StringLength(100, ErrorMessage = "City cannot exceed 100 characters.")]
    public string? City { get; set; }
    [StringLength(250, ErrorMessage = "Address cannot exceed 250 characters.")]
    public string? Address { get; set; }
    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }
    public string? Message { get; set; }
}
