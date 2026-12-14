using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles = "Company")]
public sealed class CompanyOrdersController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<CompanyOrdersController> _logger;

    public CompanyOrdersController(IApiClient apiClient, ILogger<CompanyOrdersController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new CompanyOrderListViewModel();
        try
        {
            var response = await _apiClient.SendAsync<List<OrderViewModel>>(
                HttpMethod.Get, "api/Orders", cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode || response.Value is null)
            {
                model.OrdersUnavailable = true;
                model.Message = "We couldn't load your orders. Please try again.";
                return View(model);
            }

            model.Orders = response.Value.OrderByDescending(order => order.OrderDate).ToList();
            return View(model);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not load Company orders.");
            model.OrdersUnavailable = true;
            model.Message = "Your orders are temporarily unavailable.";
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        try
        {
            var orderResponse = await _apiClient.SendAsync<OrderViewModel>(
                HttpMethod.Get, $"api/Orders/{id}", cancellationToken: cancellationToken);
            if (orderResponse.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            {
                return NotFound();
            }
            if (!orderResponse.IsSuccessStatusCode || orderResponse.Value is null)
            {
                TempData["CompanyError"] = "We couldn't load this order. Please try again.";
                return RedirectToAction(nameof(Index));
            }

            var model = new CompanyOrderDetailsViewModel { Order = orderResponse.Value };
            var historyResponse = await _apiClient.SendAsync<List<OrderStatusHistoryViewModel>>(
                HttpMethod.Get, $"api/Orders/{id}/history", cancellationToken: cancellationToken);
            if (historyResponse.IsSuccessStatusCode && historyResponse.Value is not null)
            {
                model.History = historyResponse.Value.OrderBy(item => item.UpdatedAt)
                    .ThenBy(item => item.StatusHistoryId).ToList();
            }
            else
            {
                model.HistoryUnavailable = true;
                model.Message = "Order status history is temporarily unavailable.";
            }

            if (model.Order.CurrentStatus == "Delivered")
            {
                var ratingsResponse = await _apiClient.SendAsync<List<RatingViewModel>>(
                    HttpMethod.Get, "api/Ratings", cancellationToken: cancellationToken);
                if (ratingsResponse.IsSuccessStatusCode && ratingsResponse.Value is not null)
                {
                    model.CanRate = !ratingsResponse.Value.Any(rating => rating.OrderId == id);
                }
                else
                {
                    model.RatingCheckUnavailable = true;
                }
            }

            if (TempData["CompanySuccess"] is string success) model.Message = success;
            if (TempData["CompanyError"] is string error) model.Message = error;
            return View(model);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not load order details or history for order {OrderId}.", id);
            TempData["CompanyError"] = "The API is temporarily unavailable.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ConfirmReceipt(int id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, "Delivered", null, "Receipt confirmed. The order is now marked Delivered.", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancelOrderViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["CompanyError"] = "Enter a cancellation reason of no more than 500 characters.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return await ChangeStatusAsync(id, "Cancelled", model.Notes.Trim(), "The order was cancelled.", cancellationToken);
    }

    private async Task<IActionResult> ChangeStatusAsync(
        int id, string status, string? notes, string successMessage, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _apiClient.SendAsync<OrderViewModel>(
                HttpMethod.Patch,
                $"api/Orders/{id}/status",
                new UpdateOrderStatusPayload(status, notes),
                cancellationToken: cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                TempData["CompanySuccess"] = successMessage;
            }
            else
            {
                TempData["CompanyError"] = response.StatusCode == HttpStatusCode.Conflict
                    ? "The order changed or this operation is no longer allowed. Refresh the order and try again."
                    : "We couldn't update the order status.";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not apply {Status} to order {OrderId}.", status, id);
            TempData["CompanyError"] = "The API is unavailable. The order status change was not confirmed.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private sealed record UpdateOrderStatusPayload(string Status, string? Notes);
}

