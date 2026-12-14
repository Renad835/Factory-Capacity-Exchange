using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;

namespace FactoryCapacityExchange.MVC.ViewComponents;

public sealed class NotificationBellViewComponent(
    IApiClient api,
    IMemoryCache cache,
    IUrlHelperFactory urlHelperFactory,
    ILogger<NotificationBellViewComponent> logger) : ViewComponent
{
    private static readonly TimeSpan SnapshotLifetime = TimeSpan.FromSeconds(20);

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var user = HttpContext.User;
        var userId = user.FindFirst("UserId")?.Value;
        var role = user.FindFirst("Role")?.Value ?? string.Empty;
        var returnUrl = $"{HttpContext.Request.PathBase}{HttpContext.Request.Path}{HttpContext.Request.QueryString}";
        var model = new NotificationBellViewModel { ReturnUrl = returnUrl };

        if (string.IsNullOrWhiteSpace(userId))
        {
            model.IsUnavailable = true;
            return View(model);
        }

        var cacheKey = $"fce:notification-snapshot:{role}:{userId}";
        if (!cache.TryGetValue(cacheKey, out NotificationBellSnapshot? snapshot) || snapshot is null)
        {
            snapshot = await LoadSnapshotAsync(cacheKey, HttpContext.RequestAborted);
        }

        model.IsUnavailable = snapshot.IsUnavailable;
        if (!snapshot.IsUnavailable)
        {
            var actionContext = new ActionContext(
                HttpContext,
                HttpContext.GetRouteData(),
                new ActionDescriptor());
            var url = urlHelperFactory.GetUrlHelper(actionContext);
            model.UnreadCount = snapshot.Notifications.Count(notification => !notification.IsRead);
            model.RecentItems = snapshot.Notifications
                .OrderByDescending(notification => notification.CreatedAt)
                .ThenByDescending(notification => notification.NotificationId)
                .Take(5)
                .Select(notification => NotificationLinkBuilder.Build(notification, user, url))
                .ToList();
        }

        return View(model);
    }

    private async Task<NotificationBellSnapshot> LoadSnapshotAsync(string cacheKey, CancellationToken cancellationToken)
    {
        try
        {
            var response = await api.SendAsync<List<FactoryNotificationViewModel>>(
                HttpMethod.Get,
                "api/Notifications",
                cancellationToken: cancellationToken);

            var snapshot = new NotificationBellSnapshot
            {
                Notifications = response.IsSuccessStatusCode ? response.Value ?? [] : [],
                IsUnavailable = !response.IsSuccessStatusCode || response.Value is null
            };
            cache.Set(cacheKey, snapshot, SnapshotLifetime);
            return snapshot;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogDebug(exception, "Notification preview is unavailable.");
            var snapshot = new NotificationBellSnapshot { IsUnavailable = true };
            cache.Set(cacheKey, snapshot, TimeSpan.FromSeconds(8));
            return snapshot;
        }
    }
}


