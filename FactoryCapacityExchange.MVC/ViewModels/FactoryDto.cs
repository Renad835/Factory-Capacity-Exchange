namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class FactoryDto
{
    public int FactoryId { get; set; }
    public string FactoryName { get; set; } = string.Empty;
    public string? City { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public string VerificationStatus { get; set; } = string.Empty;
    public decimal? OnTimeDeliveryRate { get; set; }
}
