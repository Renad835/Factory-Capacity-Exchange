using System.ComponentModel.DataAnnotations;

namespace FactoryCapacityExchange.MVC.Models;

public sealed class LoginViewModel
{
    [Required]
    [EmailAddress]
    [StringLength(150)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
