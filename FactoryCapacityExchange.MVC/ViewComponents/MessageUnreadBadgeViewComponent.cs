using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace FactoryCapacityExchange.MVC.ViewComponents;

public sealed class MessageUnreadBadgeViewComponent(
    IApiClient api,
    IMemoryCache cache,
    ILogger<MessageUnreadBadgeViewComponent> logger) : ViewComponent
{
    private static readonly TimeSpan SnapshotLifetime = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan FailureLifetime = TimeSpan.FromSeconds(8);

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var user = HttpContext.User;
        var role = user.FindFirst("Role")?.Value ?? string.Empty;
        var model = new MessageUnreadBadgeViewModel();

        // Admins can review conversations but are not message participants.
        if (role is not ("Company" or "Factory"))
        {
            return View(model);
        }

        if (!int.TryParse(user.FindFirst("UserId")?.Value, out var userId))
        {
            model.IsCountUnavailable = true;
            return View(model);
        }

        var cacheKey = MessageUnreadCountCache.GetKey(role, userId);
        if (!cache.TryGetValue(cacheKey, out UnreadCountSnapshot? snapshot) || snapshot is null)
        {
            snapshot = await LoadSnapshotAsync(cacheKey, role, userId, HttpContext.RequestAborted);
        }

        model.UnreadCount = snapshot.Count;
        model.IsCountUnavailable = snapshot.IsUnavailable;
        return View(model);
    }

    private async Task<UnreadCountSnapshot> LoadSnapshotAsync(
        string cacheKey,
        string role,
        int userId,
        CancellationToken cancellationToken)
    {
        try
        {
            var ordersResponse = await api.SendAsync<List<OrderViewModel>>(
                HttpMethod.Get,
                "api/Orders",
                cancellationToken: cancellationToken);

            if (!ordersResponse.IsSuccessStatusCode || ordersResponse.Value is null)
            {
                return Cache(new UnreadCountSnapshot(0, true), cacheKey, FailureLifetime);
            }

            var unreadCount = 0;
            foreach (var order in ordersResponse.Value)
            {
                var messagesResponse = await api.SendAsync<List<MessageItemViewModel>>(
                    HttpMethod.Get,
                    $"api/Orders/{order.OrderId}/messages",
                    cancellationToken: cancellationToken);

                if (!messagesResponse.IsSuccessStatusCode || messagesResponse.Value is null)
                {
                    // Hide a partial count instead of presenting an inaccurate total.
                    return Cache(new UnreadCountSnapshot(0, true), cacheKey, FailureLifetime);
                }

                unreadCount += messagesResponse.Value.Count(message =>
                    message.ReceiverId == userId && !message.IsRead);
            }

            return Cache(new UnreadCountSnapshot(unreadCount, false), cacheKey, SnapshotLifetime);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogDebug(exception, "Unread message count is unavailable for role {Role}.", role);
            return Cache(new UnreadCountSnapshot(0, true), cacheKey, FailureLifetime);
        }
    }

    private UnreadCountSnapshot Cache(UnreadCountSnapshot snapshot, string cacheKey, TimeSpan lifetime)
    {
        cache.Set(cacheKey, snapshot, lifetime);
        return snapshot;
    }

    private sealed record UnreadCountSnapshot(int Count, bool IsUnavailable);
}
