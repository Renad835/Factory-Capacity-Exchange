namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class OrderStatusHistoryViewModel
{
    public int StatusHistoryId { get; set; }
    public int OrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime UpdatedAt { get; set; }
}
