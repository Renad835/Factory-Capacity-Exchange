namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class FactoryProfilePageViewModel
{
    public FactoryDto Factory { get; set; } = new();
    public string? Message { get; set; }
}
