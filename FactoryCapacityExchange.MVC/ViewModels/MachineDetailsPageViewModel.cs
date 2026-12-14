namespace FactoryCapacityExchange.MVC.ViewModels;
public sealed class MachineDetailsPageViewModel
{
    public MachineViewModel Machine { get; set; } = new();
    public List<MachineAvailabilityViewModel> Availability { get; set; } = new();
    public bool AvailabilityUnavailable { get; set; }
    public bool IsVerifiedFactory { get; set; }
    public string? Message { get; set; }
}
