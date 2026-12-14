namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class ManufacturingRequestDto
{
    public int RequestId { get; set; }

    public int CompanyId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int Quantity { get; set; }

    public string? Material { get; set; }

    public DateOnly Deadline { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
