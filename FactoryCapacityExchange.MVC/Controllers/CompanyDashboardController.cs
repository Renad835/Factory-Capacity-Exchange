using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles = "Company")]
public sealed class CompanyDashboardController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<CompanyDashboardController> _logger;

    public CompanyDashboardController(
        IApiClient apiClient,
        ILogger<CompanyDashboardController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new CompanyDashboardViewModel();

        try
        {
            var companyResponse = await _apiClient.SendAsync<CompanyDto>(
                HttpMethod.Get,
                "api/Companies/me",
                cancellationToken: cancellationToken);

            if (companyResponse.StatusCode == HttpStatusCode.NotFound)
            {
                return RedirectToAction(nameof(Setup));
            }

            if (!companyResponse.IsSuccessStatusCode || companyResponse.Value is null)
            {
                model.Message = "We couldn't load your company profile. Please try again.";
                return View(model);
            }

            model.Company = companyResponse.Value;

            var requestsResponse = await _apiClient.SendAsync<List<ManufacturingRequestDto>>(
                HttpMethod.Get,
                "api/ManufacturingRequests/me",
                cancellationToken: cancellationToken);

            if (!requestsResponse.IsSuccessStatusCode || requestsResponse.Value is null)
            {
                model.RequestsUnavailable = true;
                model.Message = "We couldn't load your manufacturing requests. Please try again.";
                return View(model);
            }

            model.Requests = requestsResponse.Value
                .OrderByDescending(request => request.CreatedAt)
                .ToList();
            return View(model);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "The API could not be reached while loading the Company dashboard.");
            model.RequestsUnavailable = model.Company is not null;
            model.Message = "The API is currently unavailable. Please try again shortly.";
            return View(model);
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogWarning(exception, "The API request timed out while loading the Company dashboard.");
            model.RequestsUnavailable = model.Company is not null;
            model.Message = "Loading the dashboard timed out. Please try again.";
            return View(model);
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "The API returned an unexpected response while loading the Company dashboard.");
            model.RequestsUnavailable = model.Company is not null;
            model.Message = "The API returned an unexpected response. Please try again.";
            return View(model);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "An unexpected error occurred while loading the Company dashboard.");
            model.RequestsUnavailable = model.Company is not null;
            model.Message = "We couldn't load the dashboard right now. Please try again.";
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Setup(CancellationToken cancellationToken)
    {
        try
        {
            var response = await _apiClient.SendAsync<CompanyDto>(
                HttpMethod.Get,
                "api/Companies/me",
                cancellationToken: cancellationToken);

            if (response.IsSuccessStatusCode && response.Value is not null)
            {
                TempData["CompanyProfileNotice"] = "Your company profile is already set up.";
                return RedirectToAction(nameof(Index));
            }

            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                return View(new CompanyProfileSetupViewModel
                {
                    Message = "We couldn't check your company profile. Please try again shortly."
                });
            }

            return View(new CompanyProfileSetupViewModel());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "The API could not be reached while checking the Company profile.");
            return View(new CompanyProfileSetupViewModel
            {
                Message = "The API is currently unavailable. Please try again shortly."
            });
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogWarning(exception, "The API request timed out while checking the Company profile.");
            return View(new CompanyProfileSetupViewModel
            {
                Message = "Checking your profile timed out. Please try again."
            });
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "The API returned an unexpected response while checking the Company profile.");
            return View(new CompanyProfileSetupViewModel
            {
                Message = "The API returned an unexpected response. Please try again."
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "An unexpected error occurred while checking the Company profile.");
            return View(new CompanyProfileSetupViewModel
            {
                Message = "We couldn't check your profile right now. Please try again."
            });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(
        CompanyProfileSetupViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var companyName = model.CompanyName.Trim();
        if (string.IsNullOrWhiteSpace(companyName))
        {
            ModelState.AddModelError(nameof(model.CompanyName), "Company name is required.");
            return View(model);
        }

        var payload = new
        {
            CompanyName = companyName,
            City = NormalizeOptional(model.City),
            Address = NormalizeOptional(model.Address),
            Description = NormalizeOptional(model.Description)
        };

        try
        {
            var response = await _apiClient.PostJsonAsync<object, CompanyDto>(
                "api/Companies",
                payload,
                cancellationToken: cancellationToken);

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                TempData["CompanyProfileNotice"] = "A company profile already exists for this account.";
                return RedirectToAction(nameof(Index));
            }

            if (!response.IsSuccessStatusCode)
            {
                model.Message = response.StatusCode == HttpStatusCode.BadRequest
                    ? "Please review the information and try again."
                    : "We couldn't save your company profile. Please try again.";
                return View(model);
            }

            TempData["CompanyProfileSuccess"] = "Your company profile was created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "The API could not be reached while creating a Company profile.");
            model.Message = "The API is currently unavailable. Your profile was not submitted. Please try again.";
            return View(model);
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogWarning(exception, "The API request timed out while creating a Company profile.");
            model.Message = "Saving your profile timed out. Please try again.";
            return View(model);
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "The API returned an unexpected response while creating a Company profile.");
            model.Message = "The API returned an unexpected response. Please try again.";
            return View(model);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "An unexpected error occurred while creating a Company profile.");
            model.Message = "We couldn't save your profile right now. Please try again.";
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        try
        {
            var response = await _apiClient.SendAsync<CompanyDto>(
                HttpMethod.Get, "api/Companies/me", cancellationToken: cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return RedirectToAction(nameof(Setup));
            if (!response.IsSuccessStatusCode || response.Value is null)
            {
                return View(new CompanyProfileSetupViewModel
                {
                    Message = "We couldn't load your company profile. Please try again."
                });
            }

            return View(new CompanyProfileSetupViewModel
            {
                CompanyName = response.Value.CompanyName,
                City = response.Value.City,
                Address = response.Value.Address,
                Description = response.Value.Description
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not load the Company profile for editing.");
            return View(new CompanyProfileSetupViewModel { Message = "The API is temporarily unavailable." });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(CompanyProfileSetupViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            var current = await _apiClient.SendAsync<CompanyDto>(
                HttpMethod.Get, "api/Companies/me", cancellationToken: cancellationToken);
            if (current.StatusCode == HttpStatusCode.NotFound) return RedirectToAction(nameof(Setup));
            if (!current.IsSuccessStatusCode || current.Value is null)
            {
                model.Message = "We couldn't verify your company profile. Please try again.";
                return View(model);
            }

            var payload = new
            {
                CompanyName = model.CompanyName.Trim(),
                City = NormalizeOptional(model.City),
                Address = NormalizeOptional(model.Address),
                Description = NormalizeOptional(model.Description)
            };
            var response = await _apiClient.SendAsync<CompanyDto>(
                HttpMethod.Put, $"api/Companies/{current.Value.CompanyId}", payload,
                cancellationToken: cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                model.Message = "We couldn't save your profile changes. Please review the fields and try again.";
                return View(model);
            }

            TempData["CompanySuccess"] = "Your company profile was updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not update the Company profile.");
            model.Message = "The API is unavailable. Your profile update was not confirmed.";
            return View(model);
        }
    }
    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}



