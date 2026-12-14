namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class FactoryDashboardViewModel
{
    public FactoryDto Factory { get; set; } = new();
    public List<MachineViewModel> Machines { get; set; } = new();
    public List<ManufacturingRequestViewModel> Requests { get; set; } = new();
    public List<FactoryQuotationViewModel> Quotations { get; set; } = new();
    public List<FactoryOrderViewModel> Orders { get; set; } = new();
    public List<FactoryNotificationViewModel> Notifications { get; set; } = new();
    public bool MachinesUnavailable { get; set; }
    public bool RequestsUnavailable { get; set; }
    public bool QuotationsUnavailable { get; set; }
    public bool OrdersUnavailable { get; set; }
    public bool NotificationsUnavailable { get; set; }
    public string? Message { get; set; }
}
