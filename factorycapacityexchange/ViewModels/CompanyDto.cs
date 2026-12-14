namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class CompanyDto
{
    public int CompanyId { get; set; }

    public int UserId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public string? City { get; set; }

    public string? Address { get; set; }

    public string? Description { get; set; }
}
