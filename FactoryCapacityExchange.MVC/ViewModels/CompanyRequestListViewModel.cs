namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class CompanyRequestListViewModel
{
    public List<ManufacturingRequestDto> Requests { get; set; } = new();
    public string? Message { get; set; }
    public bool RequestsUnavailable { get; set; }
}
