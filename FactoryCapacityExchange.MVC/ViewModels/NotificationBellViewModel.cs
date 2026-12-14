namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class NotificationBellViewModel
{
    public List<NotificationItemViewModel> RecentItems { get; set; } = [];
    public int UnreadCount { get; set; }
    public bool IsUnavailable { get; set; }
    public string ReturnUrl { get; set; } = "/";
}

public sealed class NotificationBellSnapshot
{
    public List<FactoryNotificationViewModel> Notifications { get; set; } = [];
    public bool IsUnavailable { get; set; }
}
