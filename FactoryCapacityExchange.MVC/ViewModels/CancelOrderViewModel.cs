using System.ComponentModel.DataAnnotations;
namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class CancelOrderViewModel
{
    [Required(ErrorMessage = "Please provide a cancellation reason.")]
    [StringLength(450, ErrorMessage = "The reason cannot exceed 450 characters.")]
    public string Notes { get; set; } = string.Empty;
}

