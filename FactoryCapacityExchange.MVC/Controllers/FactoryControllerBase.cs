using System.Net;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

public abstract class FactoryControllerBase : Controller
{
    protected readonly IApiClient ApiClient;
    protected readonly ILogger Logger;

    protected FactoryControllerBase(IApiClient apiClient, ILogger logger)
    {
        ApiClient = apiClient;
        Logger = logger;
    }

    protected Task<ApiResponse<FactoryDto>> GetMyFactoryAsync(CancellationToken cancellationToken) =>
        ApiClient.SendAsync<FactoryDto>(HttpMethod.Get, "api/Factories/me", cancellationToken: cancellationToken);

    protected async Task<IActionResult?> RequireVerifiedFactoryAsync(CancellationToken cancellationToken)
    {
        ApiResponse<FactoryDto> response;
        try
        {
            response = await GetMyFactoryAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            Logger.LogWarning(exception, "Could not verify the Factory profile before a write operation.");
            TempData["FactoryError"] = "The API is temporarily unavailable. This action was not submitted.";
            return RedirectToAction("Index", "FactoryDashboard");
        }
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            TempData["FactoryNotice"] = "Create your factory profile to continue onboarding.";
            return RedirectToAction("Setup", "FactoryProfile");
        }

        if (!response.IsSuccessStatusCode || response.Value is null)
        {
            TempData["FactoryError"] = "We couldn't verify your factory profile. Please try again.";
            return RedirectToAction("Index", "FactoryDashboard");
        }

        if (!string.Equals(response.Value.VerificationStatus, "Verified", StringComparison.Ordinal))
        {
            TempData["FactoryNotice"] = "This action becomes available after your factory is verified.";
            return RedirectToAction("Index", "FactoryDashboard");
        }

        return null;
    }

    protected static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
