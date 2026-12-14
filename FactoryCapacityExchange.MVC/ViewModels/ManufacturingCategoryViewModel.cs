namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class ManufacturingCategoryViewModel
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
}
