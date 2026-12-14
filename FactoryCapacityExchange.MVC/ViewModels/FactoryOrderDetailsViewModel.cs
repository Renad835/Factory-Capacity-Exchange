namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class FactoryOrderDetailsViewModel
{
    public FactoryOrderViewModel Order { get; set; } = new();
    public List<OrderHistoryViewModel> History { get; set; } = new();
    public bool HistoryUnavailable { get; set; }
    public string? Message { get; set; }
}
