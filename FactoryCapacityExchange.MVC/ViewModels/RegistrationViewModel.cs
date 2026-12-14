using System.ComponentModel.DataAnnotations;

namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class RegistrationViewModel
{
    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "Phone number")]
    public string? Phone { get; set; }

    [Required]
    [RegularExpression("^(Company|Factory)$", ErrorMessage = "Choose Company or Factory.")]
    public string Role { get; set; } = "Company";

    [Required, StringLength(128, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? Message { get; set; }
}
