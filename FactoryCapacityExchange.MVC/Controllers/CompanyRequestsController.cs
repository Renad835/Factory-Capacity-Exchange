using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles = "Company")]
public sealed class CompanyRequestsController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<CompanyRequestsController> _logger;

    public CompanyRequestsController(IApiClient apiClient, ILogger<CompanyRequestsController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new CompanyRequestListViewModel();
        try
        {
            var response = await _apiClient.SendAsync<List<ManufacturingRequestDto>>(
                HttpMethod.Get, "api/ManufacturingRequests/me", cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode || response.Value is null)
            {
                model.RequestsUnavailable = true;
                model.Message = "We couldn't load your requests. Please try again.";
                return View(model);
            }

            model.Requests = response.Value.OrderByDescending(request => request.CreatedAt).ToList();
            return View(model);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not load Company manufacturing requests.");
            model.RequestsUnavailable = true;
            model.Message = "Your requests are temporarily unavailable.";
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new CreateManufacturingRequestViewModel();
        await LoadCategoriesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateManufacturingRequestViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(model, cancellationToken);
            return View(model);
        }

        var payload = new CreateRequestPayload(
            model.CategoryId!.Value,
            model.ProductName.Trim(),
            NormalizeOptional(model.Description),
            model.Quantity,
            NormalizeOptional(model.Material),
            model.Deadline);

        try
        {
            var response = await _apiClient.PostJsonAsync<CreateRequestPayload, ManufacturingRequestDto>(
                "api/ManufacturingRequests", payload, cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                model.Message = response.StatusCode == HttpStatusCode.Conflict
                    ? "The request could not be created. Check that your company profile is ready and the request is valid."
                    : response.StatusCode == HttpStatusCode.BadRequest
                        ? "Please review the category and deadline, then try again."
                        : "We couldn't create your request. Please try again.";
                await LoadCategoriesAsync(model, cancellationToken);
                return View(model);
            }

            TempData["CompanySuccess"] = "Your manufacturing request was created.";
            if (response.Value is not null)
            {
                return RedirectToAction(nameof(Details), new { id = response.Value.RequestId });
            }

            return RedirectToAction(nameof(Index));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not create a Company manufacturing request.");
            model.Message = "The API is unavailable. Your request was not confirmed as saved.";
            await LoadCategoriesAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        try
        {
            var requestResponse = await _apiClient.SendAsync<ManufacturingRequestDto>(
                HttpMethod.Get, $"api/ManufacturingRequests/{id}", cancellationToken: cancellationToken);
            if (requestResponse.StatusCode == HttpStatusCode.NotFound ||
                requestResponse.StatusCode == HttpStatusCode.Forbidden)
            {
                return NotFound();
            }
            if (!requestResponse.IsSuccessStatusCode || requestResponse.Value is null)
            {
                TempData["CompanyError"] = "We couldn't load this request. Please try again.";
                return RedirectToAction(nameof(Index));
            }

            var model = new CompanyRequestDetailsViewModel { Request = requestResponse.Value };
            var quotationsResponse = await _apiClient.SendAsync<List<QuotationViewModel>>(
                HttpMethod.Get, $"api/ManufacturingRequests/{id}/quotations", cancellationToken: cancellationToken);
            if (quotationsResponse.IsSuccessStatusCode && quotationsResponse.Value is not null)
            {
                model.Quotations = quotationsResponse.Value
                    .OrderByDescending(quotation => quotation.CreatedAt)
                    .ToList();
            }
            else
            {
                model.QuotationsUnavailable = true;
                model.Message = "Quotation information is temporarily unavailable.";
            }

            if (TempData["RequestMessage"] is string message) model.Message = message;
            return View(model);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not load request details or quotations.");
            TempData["CompanyError"] = "The API is temporarily unavailable.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _apiClient.SendAsync<ManufacturingRequestDto>(
                HttpMethod.Patch, $"api/ManufacturingRequests/{id}/cancel", cancellationToken: cancellationToken);
            TempData[response.IsSuccessStatusCode ? "RequestMessage" : "CompanyError"] = response.IsSuccessStatusCode
                ? "The request was cancelled."
                : response.StatusCode == HttpStatusCode.Conflict
                    ? "This request can no longer be cancelled."
                    : "We couldn't cancel this request.";
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not cancel manufacturing request {RequestId}.", id);
            TempData["CompanyError"] = "The API is unavailable. The request cancellation was not confirmed.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptQuotation(int requestId, int quotationId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _apiClient.PostJsonAsync<AcceptQuotationPayload, OrderViewModel>(
                "api/Orders", new AcceptQuotationPayload(quotationId), cancellationToken: cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                TempData["CompanySuccess"] = "The quotation was accepted and an order was created.";
                if (response.Value is not null)
                {
                    return RedirectToAction("Details", "CompanyOrders", new { id = response.Value.OrderId });
                }

                return RedirectToAction(nameof(Details), new { id = requestId });
            }

            TempData["RequestMessage"] = response.StatusCode == HttpStatusCode.Conflict
                ? "This quotation can no longer be accepted. The request or quotation status may have changed."
                : "We couldn't accept this quotation. Please refresh and try again.";
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not accept quotation {QuotationId}.", quotationId);
            TempData["RequestMessage"] = "The API is unavailable. Order creation was not confirmed.";
        }

        return RedirectToAction(nameof(Details), new { id = requestId });
    }

    private async Task LoadCategoriesAsync(CreateManufacturingRequestViewModel model, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _apiClient.SendAsync<List<ManufacturingCategoryViewModel>>(
                HttpMethod.Get, "api/ManufacturingCategories", cancellationToken: cancellationToken);
            if (response.IsSuccessStatusCode && response.Value is not null)
            {
                model.Categories = response.Value;
            }
            else
            {
                model.Message ??= "Manufacturing categories are temporarily unavailable.";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not load manufacturing categories.");
            model.Message ??= "Manufacturing categories are temporarily unavailable.";
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record CreateRequestPayload(
        int CategoryId, string ProductName, string? Description, int Quantity, string? Material, DateOnly Deadline);

    private sealed record AcceptQuotationPayload(int QuotationId);
}

