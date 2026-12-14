using System.Security.Claims;
using System.Text.RegularExpressions;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Services;

public static partial class NotificationLinkBuilder
{
    [GeneratedRegex(@"\border\s+#?(\d+)\b", RegexOptions.IgnoreCase)]
    private static partial Regex OrderReference();

    [GeneratedRegex(@"\brequest\s+#?(\d+)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RequestReference();

    public static NotificationItemViewModel Build(
        FactoryNotificationViewModel notification,
        ClaimsPrincipal user,
        IUrlHelper url)
    {
        var item = new NotificationItemViewModel { Notification = notification };
        var order = OrderReference().Match(notification.Message);
        if (order.Success && int.TryParse(order.Groups[1].Value, out var orderId))
        {
            item.LinkLabel = $"Open order #{orderId}";
            item.Link = user.IsInRole("Admin")
                ? url.Action("OrderDetails", "AdminMonitoring", new { id = orderId })
                : user.IsInRole("Company")
                    ? url.Action("Details", "CompanyOrders", new { id = orderId })
                    : url.Action("Details", "FactoryOrders", new { id = orderId });
            return item;
        }

        var request = RequestReference().Match(notification.Message);
        if (request.Success && int.TryParse(request.Groups[1].Value, out var requestId))
        {
            item.LinkLabel = $"Open request #{requestId}";
            item.Link = user.IsInRole("Admin")
                ? url.Action("RequestDetails", "AdminMonitoring", new { id = requestId })
                : user.IsInRole("Company")
                    ? url.Action("Details", "CompanyRequests", new { id = requestId })
                    : url.Action("Details", "FactoryRequests", new { id = requestId });
        }

        return item;
    }
}


