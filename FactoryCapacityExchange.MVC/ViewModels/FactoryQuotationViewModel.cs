namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class FactoryQuotationViewModel
{
    public int QuotationId { get; set; }
    public int RequestId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int FactoryId { get; set; }
    public string FactoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DeliveryDays { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
