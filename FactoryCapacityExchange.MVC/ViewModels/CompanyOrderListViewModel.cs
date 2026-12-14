namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class CompanyOrderListViewModel
{
    public List<OrderViewModel> Orders { get; set; } = new();
    public string? Message { get; set; }
    public bool OrdersUnavailable { get; set; }
}
