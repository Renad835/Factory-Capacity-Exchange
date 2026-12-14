using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles = "Admin,Company,Factory")]
public sealed class NotificationsController(
    IApiClient api,
    IMemoryCache cache,
    ILogger<NotificationsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var response = await api.SendAsync<List<FactoryNotificationViewModel>>(
                HttpMethod.Get,
                "api/Notifications",
                cancellationToken: cancellationToken);

            if (!response.IsSuccessStatusCode || response.Value is null)
            {
                return View(new NotificationsPageViewModel { Message = "Notifications are temporarily unavailable." });
            }

            var items = response.Value
                .OrderByDescending(item => item.CreatedAt)
                .ThenByDescending(item => item.NotificationId)
                .Select(item => NotificationLinkBuilder.Build(item, User, Url))
                .ToList();

            return View(new NotificationsPageViewModel
            {
                Items = items,
                Message = TempData["NotificationNotice"] as string
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(exception, "Could not load notifications.");
            return View(new NotificationsPageViewModel { Message = "Notifications are temporarily unavailable." });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        try
        {
            var response = await api.SendAsync<FactoryNotificationViewModel>(
                HttpMethod.Patch,
                $"api/Notifications/{id}/read",
                cancellationToken: cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var userId = User.FindFirst("UserId")?.Value ?? string.Empty;
                var role = User.FindFirst("Role")?.Value ?? string.Empty;
                cache.Remove($"fce:notification-snapshot:{role}:{userId}");
                TempData["NotificationNotice"] = "Notification marked as read.";
            }
            else
            {
                TempData["NotificationNotice"] = response.StatusCode == HttpStatusCode.NotFound
                    ? "Notification not found."
                    : "Notification could not be updated.";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(exception, "Could not mark notification {NotificationId} read.", id);
            TempData["NotificationNotice"] = "The API is temporarily unavailable.";
        }

        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }
}
