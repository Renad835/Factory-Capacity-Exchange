namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class CompanyOrderDetailsViewModel
{
    public OrderViewModel Order { get; set; } = new();
    public List<OrderStatusHistoryViewModel> History { get; set; } = new();
    public string? Message { get; set; }
    public bool HistoryUnavailable { get; set; }
    public bool CanRate { get; set; }
    public bool RatingCheckUnavailable { get; set; }
}
