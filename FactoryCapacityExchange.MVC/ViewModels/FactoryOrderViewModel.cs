namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class FactoryOrderViewModel
{
    public int OrderId { get; set; }
    public int RequestId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int QuotationId { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int FactoryId { get; set; }
    public string FactoryName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal TotalPrice { get; set; }
    public string CurrentStatus { get; set; } = string.Empty;
    public DateOnly? DeliveryDate { get; set; }
}
