namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class MachineViewModel
{
    public int MachineId { get; set; }
    public int FactoryId { get; set; }
    public string FactoryName { get; set; } = string.Empty;
    public string MachineCode { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public string? MachineType { get; set; }
    public decimal? Capacity { get; set; }
    public string? Manufacturer { get; set; }
    public int? InstallationYear { get; set; }
    public decimal? HealthScore { get; set; }
}
