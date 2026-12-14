using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles="Admin,Company,Factory")]
public sealed class MessagesController(IApiClient api,ILogger<MessagesController> logger,IMemoryCache cache):Controller
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct){try{var r=await api.SendAsync<List<OrderViewModel>>(HttpMethod.Get,"api/Orders",cancellationToken:ct);return View(new MessagesIndexViewModel{Orders=r.Value??new(),Unavailable=!r.IsSuccessStatusCode,Message=!r.IsSuccessStatusCode?"Your conversations are temporarily unavailable.":TempData["MessageNotice"] as string});}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){logger.LogWarning(ex,"Could not load conversation orders.");return View(new MessagesIndexViewModel{Unavailable=true,Message="Your conversations are temporarily unavailable."});}}
    [HttpGet]
    public async Task<IActionResult> Order(int id, CancellationToken ct)
    {
        string? readNotice = null;
        try
        {
            var order = await api.SendAsync<OrderViewModel>(HttpMethod.Get, $"api/Orders/{id}", cancellationToken: ct);
            if (order.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden) return NotFound();
            if (!order.IsSuccessStatusCode || order.Value is null) return RedirectToAction(nameof(Index));

            var currentId = int.TryParse(User.FindFirst("UserId")?.Value, out var parsed) ? parsed : (int?)null;
            var currentRole = GetParticipantRole();
            if (currentRole is not null && currentId.HasValue)
            {
                try
                {
                    var markRead = await api.SendAsync<object>(
                        HttpMethod.Patch,
                        $"api/Orders/{id}/messages/read",
                        cancellationToken: ct);
                    if (markRead.IsSuccessStatusCode)
                    {
                        MessageUnreadCountCache.Invalidate(cache, currentRole, currentId);
                    }
                    else
                    {
                        logger.LogWarning("API returned {StatusCode} while marking received messages read for order {OrderId}.", markRead.StatusCode, id);
                        readNotice = "The conversation is available, but its read status could not be updated.";
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
                {
                    logger.LogWarning(ex, "Could not mark received messages read for order {OrderId}.", id);
                    readNotice = "The conversation is available, but its read status could not be updated.";
                }
            }

            var result = await api.SendAsync<List<MessageItemViewModel>>(
                HttpMethod.Get, $"api/Orders/{id}/messages", cancellationToken: ct);
            if (result.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden) return NotFound();
            if (!result.IsSuccessStatusCode)
            {
                TempData["MessageNotice"] = "Messages for this order are temporarily unavailable.";
                return RedirectToAction(nameof(Index));
            }

            var messages = (result.Value ?? new()).OrderBy(x => x.SentAt).ThenBy(x => x.MessageId).ToList();
            foreach (var message in messages)
            {
                message.SenderLabel = User.IsInRole("Admin")
                    ? $"Participant #{message.SenderId}"
                    : message.SenderId == currentId ? "You" : $"Other participant · User #{message.SenderId}";
            }

            var notice = TempData["MessageNotice"] as string;
            if (!string.IsNullOrWhiteSpace(readNotice))
            {
                notice = string.IsNullOrWhiteSpace(notice) ? readNotice : $"{notice} {readNotice}";
            }

            return View(new OrderConversationViewModel
            {
                Order = order.Value,
                CanSend = !User.IsInRole("Admin"),
                Messages = messages,
                Message = notice
            });
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(ex, "Could not load conversation for order {OrderId}.", id);
            TempData["MessageNotice"] = "The API is temporarily unavailable.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost,Authorize(Roles="Company,Factory"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int id, SendMessageViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["MessageNotice"] = "Enter a message of up to 2000 characters.";
            return RedirectToAction(nameof(Order), new { id });
        }

        try
        {
            var response = await api.PostJsonAsync<MessagePayload, MessageItemViewModel>(
                $"api/Orders/{id}/messages", new MessagePayload(model.Content.Trim()), cancellationToken: ct);

            if (response.IsSuccessStatusCode)
            {
                TempData["MessageNotice"] = "Message sent.";
                var senderRole = GetParticipantRole();
                var senderId = int.TryParse(User.FindFirst("UserId")?.Value, out var parsed) ? parsed : (int?)null;
                MessageUnreadCountCache.Invalidate(cache, senderRole, senderId);

                if (response.Value is not null)
                {
                    var recipientRole = senderRole == "Company" ? "Factory" : "Company";
                    MessageUnreadCountCache.Invalidate(cache, recipientRole, response.Value.ReceiverId);
                }
            }
            else
            {
                TempData["MessageNotice"] = response.StatusCode == HttpStatusCode.NotFound
                    ? "Order not found."
                    : response.StatusCode == HttpStatusCode.Forbidden
                        ? "You cannot message participants on this order."
                        : "Message could not be sent. Check the content and try again.";
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(ex, "Could not send order message {OrderId}.", id);
            TempData["MessageNotice"] = "The API is unavailable. Message delivery was not confirmed.";
        }

        return RedirectToAction(nameof(Order), new { id });
    }

    private string? GetParticipantRole() => User.IsInRole("Company") ? "Company" : User.IsInRole("Factory") ? "Factory" : null;

    private sealed record MessagePayload(string Content);
}
