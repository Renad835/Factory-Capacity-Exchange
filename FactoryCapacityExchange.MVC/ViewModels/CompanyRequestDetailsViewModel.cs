namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class CompanyRequestDetailsViewModel
{
    public ManufacturingRequestDto Request { get; set; } = new();
    public List<QuotationViewModel> Quotations { get; set; } = new();
    public string? Message { get; set; }
    public bool QuotationsUnavailable { get; set; }
}
