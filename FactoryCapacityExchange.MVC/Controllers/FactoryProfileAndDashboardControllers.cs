using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles = "Factory")]
public sealed class FactoryProfileController(IApiClient api, ILogger<FactoryProfileController> logger) : FactoryControllerBase(api, logger)
{
    [HttpGet]
    public async Task<IActionResult> Setup(CancellationToken ct)
    {
        var profile = await GetMyFactoryAsync(ct);
        if (profile.IsSuccessStatusCode && profile.Value is not null) return RedirectToAction(nameof(Index));
        if (profile.StatusCode != HttpStatusCode.NotFound) TempData["FactoryError"] = "We couldn't check your factory profile. Please try again.";
        return View(new FactoryProfileFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(FactoryProfileFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var result = await ApiClient.PostJsonAsync<ProfilePayload, FactoryDto>("api/Factories", ProfilePayload.From(model), cancellationToken: ct);
            if (result.IsSuccessStatusCode)
            {
                TempData["FactorySuccess"] = "Factory profile created. It is pending Admin verification.";
                return RedirectToAction("Index", "FactoryDashboard");
            }
            model.Message = result.StatusCode == HttpStatusCode.Conflict ? "A factory profile already exists for this account." : "We couldn't create the factory profile. Check the fields and try again.";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { Logger.LogWarning(ex, "Factory profile creation failed."); model.Message = "The API is temporarily unavailable. The profile was not confirmed as saved."; }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await GetMyFactoryAsync(ct);
        if (result.StatusCode == HttpStatusCode.NotFound) return RedirectToAction(nameof(Setup));
        if (!result.IsSuccessStatusCode || result.Value is null) { TempData["FactoryError"] = "We couldn't load your profile."; return RedirectToAction("Index", "FactoryDashboard"); }
        return View(new FactoryProfilePageViewModel { Factory = result.Value, Message = TempData["FactorySuccess"] as string ?? TempData["FactoryNotice"] as string });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(CancellationToken ct)
    {
        var result = await GetMyFactoryAsync(ct);
        if (result.StatusCode == HttpStatusCode.NotFound) return RedirectToAction(nameof(Setup));
        if (!result.IsSuccessStatusCode || result.Value is null) { TempData["FactoryError"] = "We couldn't load your profile."; return RedirectToAction(nameof(Index)); }
        return View(new FactoryProfileFormViewModel { FactoryName = result.Value.FactoryName, City = result.Value.City, Address = result.Value.Address, Description = result.Value.Description });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(FactoryProfileFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        var profile = await GetMyFactoryAsync(ct);
        if (profile.StatusCode == HttpStatusCode.NotFound) return RedirectToAction(nameof(Setup));
        if (!profile.IsSuccessStatusCode || profile.Value is null) { model.Message = "We couldn't load your profile for editing."; return View(model); }
        try
        {
            var result = await ApiClient.SendAsync<FactoryDto>(HttpMethod.Put, $"api/Factories/{profile.Value.FactoryId}", ProfilePayload.From(model), cancellationToken: ct);
            if (result.IsSuccessStatusCode) { TempData["FactorySuccess"] = "Factory profile updated."; return RedirectToAction(nameof(Index)); }
            model.Message = result.StatusCode == HttpStatusCode.NotFound ? "Factory profile was not found." : "We couldn't update the profile. Please review the fields.";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { Logger.LogWarning(ex, "Factory profile update failed."); model.Message = "The API is temporarily unavailable."; }
        return View(model);
    }

    private sealed record ProfilePayload(string FactoryName, string? City, string? Address, string? Description)
    {
        public static ProfilePayload From(FactoryProfileFormViewModel m) => new(m.FactoryName.Trim(), NormalizeOptional(m.City), NormalizeOptional(m.Address), NormalizeOptional(m.Description));
    }
}

[Authorize(Roles = "Factory")]
public sealed class FactoryDashboardController(IApiClient api, ILogger<FactoryDashboardController> logger) : FactoryControllerBase(api, logger)
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var profile = await GetMyFactoryAsync(ct);
        if (profile.StatusCode == HttpStatusCode.NotFound) return RedirectToAction("Setup", "FactoryProfile");
        if (!profile.IsSuccessStatusCode || profile.Value is null) { TempData["FactoryError"] = "Factory dashboard data is temporarily unavailable."; return View(new FactoryDashboardViewModel()); }
        var model = new FactoryDashboardViewModel { Factory = profile.Value, Message = TempData["FactorySuccess"] as string ?? TempData["FactoryNotice"] as string ?? TempData["FactoryError"] as string };
        await Load<MachineViewModel>("api/Machines", v => model.Machines = v ?? new(), v => model.MachinesUnavailable = v, ct);
        await Load<ManufacturingRequestViewModel>("api/ManufacturingRequests", v => model.Requests = v ?? new(), v => model.RequestsUnavailable = v, ct);
        await Load<FactoryQuotationViewModel>("api/Quotations", v => model.Quotations = v ?? new(), v => model.QuotationsUnavailable = v, ct);
        await Load<FactoryOrderViewModel>("api/Orders", v => model.Orders = v ?? new(), v => model.OrdersUnavailable = v, ct);
        await Load<FactoryNotificationViewModel>("api/Notifications", v => model.Notifications = v ?? new(), v => model.NotificationsUnavailable = v, ct);
        return View(model);
    }

    private async Task Load<T>(string path, Action<List<T>> assign, Action<bool> unavailable, CancellationToken ct)
    {
        try { var r = await ApiClient.SendAsync<List<T>>(HttpMethod.Get, path, cancellationToken: ct); if (r.IsSuccessStatusCode && r.Value is not null) assign(r.Value); else unavailable(true); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { Logger.LogWarning(ex, "Could not load Factory dashboard resource {Path}.", path); unavailable(true); }
    }
}
