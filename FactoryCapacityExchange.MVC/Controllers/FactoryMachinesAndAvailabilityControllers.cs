using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles = "Factory")]
public sealed class FactoryMachinesController(IApiClient api, ILogger<FactoryMachinesController> logger) : FactoryControllerBase(api, logger)
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct)
    {
        try { var r = await ApiClient.SendAsync<List<MachineViewModel>>(HttpMethod.Get, "api/Machines", cancellationToken: ct); var profile = await GetMyFactoryAsync(ct); return View(new MachineListPageViewModel { Machines = r.Value ?? new(), IsVerifiedFactory = profile.IsSuccessStatusCode && profile.Value?.VerificationStatus == "Verified", Message = !r.IsSuccessStatusCode ? "Machines are temporarily unavailable." : null }); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { Logger.LogWarning(ex, "Could not load Factory machines."); return View(new MachineListPageViewModel { Message = "Machines are temporarily unavailable." }); }
    }
    [HttpGet] public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var m = await ApiClient.SendAsync<MachineViewModel>(HttpMethod.Get, $"api/Machines/{id}", cancellationToken: ct);
        if (m.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden) return NotFound();
        if (!m.IsSuccessStatusCode || m.Value is null) { TempData["FactoryError"] = "Machine details are unavailable."; return RedirectToAction(nameof(Index)); }
        var profile = await GetMyFactoryAsync(ct);
        var page = new MachineDetailsPageViewModel { Machine = m.Value, IsVerifiedFactory = profile.IsSuccessStatusCode && profile.Value?.VerificationStatus == "Verified" };
        try { var a = await ApiClient.SendAsync<List<MachineAvailabilityViewModel>>(HttpMethod.Get, $"api/Machines/{id}/availability", cancellationToken: ct); if (a.IsSuccessStatusCode) page.Availability = a.Value ?? new(); else page.AvailabilityUnavailable = true; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { Logger.LogWarning(ex, "Could not load machine availability."); page.AvailabilityUnavailable = true; }
        page.Message = TempData["FactorySuccess"] as string ?? TempData["FactoryError"] as string;
        return View(page);
    }
    [HttpGet] public async Task<IActionResult> Create(CancellationToken ct)
    {
        var guard = await RequireVerifiedFactoryAsync(ct); if (guard is not null) return guard;
        var model = new MachineFormViewModel(); await LoadTypes(model, ct); return View(model);
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Create(MachineFormViewModel model, CancellationToken ct)
    {
        var guard = await RequireVerifiedFactoryAsync(ct); if (guard is not null) return guard;
        if (!ModelState.IsValid) { await LoadTypes(model, ct); return View(model); }
        try { var r = await ApiClient.PostJsonAsync<MachinePayload, MachineViewModel>("api/Machines", MachinePayload.From(model), cancellationToken: ct); if (r.IsSuccessStatusCode) { TempData["FactorySuccess"] = "Machine created."; return RedirectToAction(nameof(Index)); } model.Message = r.StatusCode == HttpStatusCode.Conflict ? "This machine code is already in use." : r.StatusCode == HttpStatusCode.BadRequest ? "Check the machine type and field values." : "Machine could not be created."; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; } catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { Logger.LogWarning(ex, "Machine create failed."); model.Message = "The API is temporarily unavailable."; }
        await LoadTypes(model, ct); return View(model);
    }
    [HttpGet] public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var guard = await RequireVerifiedFactoryAsync(ct); if (guard is not null) return guard;
        var r = await ApiClient.SendAsync<MachineViewModel>(HttpMethod.Get, $"api/Machines/{id}", cancellationToken: ct); if (r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden) return NotFound(); if (!r.IsSuccessStatusCode || r.Value is null) return RedirectToAction(nameof(Index));
        var m = r.Value; var model = new MachineFormViewModel { MachineCode=m.MachineCode, MachineName=m.MachineName, MachineType=m.MachineType, Capacity=m.Capacity, Manufacturer=m.Manufacturer, InstallationYear=m.InstallationYear }; await LoadTypes(model, ct); ViewData["MachineId"] = id; return View(model);
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Edit(int id, MachineFormViewModel model, CancellationToken ct)
    {
        var guard = await RequireVerifiedFactoryAsync(ct); if (guard is not null) return guard;
        ViewData["MachineId"] = id; if (!ModelState.IsValid) { await LoadTypes(model, ct); return View(model); }
        try { var r = await ApiClient.SendAsync<MachineViewModel>(HttpMethod.Put, $"api/Machines/{id}", MachinePayload.From(model), cancellationToken: ct); if (r.IsSuccessStatusCode) { TempData["FactorySuccess"]="Machine updated."; return RedirectToAction(nameof(Details), new { id }); } model.Message = r.StatusCode == HttpStatusCode.Conflict ? "Machine code is already in use." : "Machine could not be updated."; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; } catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { Logger.LogWarning(ex, "Machine update failed."); model.Message="The API is temporarily unavailable."; }
        await LoadTypes(model, ct); return View(model);
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var guard = await RequireVerifiedFactoryAsync(ct); if (guard is not null) return guard;
        try { var r = await ApiClient.SendAsync<object>(HttpMethod.Delete, $"api/Machines/{id}", cancellationToken: ct); TempData[r.IsSuccessStatusCode ? "FactorySuccess" : "FactoryError"] = r.IsSuccessStatusCode ? "Machine deleted." : r.StatusCode == HttpStatusCode.Conflict ? "This machine has availability or related records and cannot be deleted." : "Machine could not be deleted."; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; } catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { Logger.LogWarning(ex, "Machine delete failed."); TempData["FactoryError"]="The API is temporarily unavailable."; }
        return RedirectToAction(nameof(Index));
    }
    private async Task LoadTypes(MachineFormViewModel model, CancellationToken ct) { try { var r=await ApiClient.SendAsync<List<MachineTypeCategoryViewModel>>(HttpMethod.Get,"api/MachineTypeCategories",cancellationToken:ct); if(r.IsSuccessStatusCode) model.MachineTypes=r.Value??new(); else model.Message ??="Machine types could not be loaded."; } catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;} catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load machine types."); model.Message ??="Machine types could not be loaded.";} }
    private sealed record MachinePayload(string MachineCode,string MachineName,string? MachineType,decimal? Capacity,string? Manufacturer,int? InstallationYear) { public static MachinePayload From(MachineFormViewModel m)=>new(m.MachineCode.Trim(),m.MachineName.Trim(),NormalizeOptional(m.MachineType),m.Capacity,NormalizeOptional(m.Manufacturer),m.InstallationYear); }
}

public sealed class MachineListPageViewModel { public List<MachineViewModel> Machines { get; set; } = new(); public bool IsVerifiedFactory { get; set; } public string? Message { get; set; } }

[Authorize(Roles = "Factory")]
public sealed class FactoryAvailabilityController(IApiClient api, ILogger<FactoryAvailabilityController> logger) : FactoryControllerBase(api, logger)
{
    [HttpGet] public async Task<IActionResult> Index(int machineId,CancellationToken ct) { var guard=await CheckMachine(machineId,ct); if(guard is not null)return guard; var p=await Load(machineId,ct); return View(p); }
    [HttpGet] public async Task<IActionResult> Create(int machineId,CancellationToken ct) { var guard=await RequireVerifiedFactoryAsync(ct); if(guard is not null)return guard; var check=await CheckMachine(machineId,ct); if(check is not null)return check; ViewData["MachineId"]=machineId; return View(new CreateMachineAvailabilityViewModel()); }
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Create(int machineId,CreateMachineAvailabilityViewModel model,CancellationToken ct) { var guard=await RequireVerifiedFactoryAsync(ct); if(guard is not null)return guard; ViewData["MachineId"]=machineId; if(!ModelState.IsValid)return View(model); try { var r=await ApiClient.PostJsonAsync<AvailabilityPayload,MachineAvailabilityViewModel>($"api/Machines/{machineId}/availability",AvailabilityPayload.From(model),cancellationToken:ct); if(r.IsSuccessStatusCode)return RedirectToAction(nameof(Index),new{machineId}); model.Message=r.StatusCode==HttpStatusCode.Conflict?"This period overlaps existing availability.":"Availability could not be saved. Check the values."; } catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;} catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Availability create failed.");model.Message="The API is temporarily unavailable.";} return View(model); }
    [HttpGet] public async Task<IActionResult> Edit(int machineId,int availabilityId,CancellationToken ct) { var guard=await RequireVerifiedFactoryAsync(ct); if(guard is not null)return guard; var check=await CheckMachine(machineId,ct);if(check is not null)return check;var list=await Load(machineId,ct);var item=list.Availability.FirstOrDefault(x=>x.AvailabilityId==availabilityId);if(item is null)return NotFound();ViewData["MachineId"]=machineId;ViewData["AvailabilityId"]=availabilityId;return View(new UpdateMachineAvailabilityViewModel{StartDate=item.StartDate,EndDate=item.EndDate,AvailableHours=item.AvailableHours,PricePerHour=item.PricePerHour}); }
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Edit(int machineId,int availabilityId,UpdateMachineAvailabilityViewModel model,CancellationToken ct) { var guard=await RequireVerifiedFactoryAsync(ct);if(guard is not null)return guard;ViewData["MachineId"]=machineId;ViewData["AvailabilityId"]=availabilityId;if(!ModelState.IsValid)return View(model);try{var r=await ApiClient.SendAsync<MachineAvailabilityViewModel>(HttpMethod.Put,$"api/Machines/{machineId}/availability/{availabilityId}",AvailabilityPayload.From(model),cancellationToken:ct);if(r.IsSuccessStatusCode)return RedirectToAction(nameof(Index),new{machineId});model.Message=r.StatusCode==HttpStatusCode.Conflict?"This period overlaps another availability period.":"Availability could not be updated.";}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Availability update failed.");model.Message="The API is temporarily unavailable.";}return View(model); }
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int machineId,int availabilityId,CancellationToken ct){var guard=await RequireVerifiedFactoryAsync(ct);if(guard is not null)return guard;try{var r=await ApiClient.SendAsync<object>(HttpMethod.Delete,$"api/Machines/{machineId}/availability/{availabilityId}",cancellationToken:ct);TempData[r.IsSuccessStatusCode?"FactorySuccess":"FactoryError"]=r.IsSuccessStatusCode?"Availability deleted.":"Availability could not be deleted.";}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Availability delete failed.");TempData["FactoryError"]="The API is temporarily unavailable.";}return RedirectToAction(nameof(Index),new{machineId});}
    private async Task<IActionResult?> CheckMachine(int id,CancellationToken ct){var r=await ApiClient.SendAsync<MachineViewModel>(HttpMethod.Get,$"api/Machines/{id}",cancellationToken:ct);return !r.IsSuccessStatusCode||r.Value is null?NotFound():null;}
    private async Task<MachineDetailsPageViewModel> Load(int id,CancellationToken ct){var m=await ApiClient.SendAsync<MachineViewModel>(HttpMethod.Get,$"api/Machines/{id}",cancellationToken:ct);var profile=await GetMyFactoryAsync(ct);var p=new MachineDetailsPageViewModel{Machine=m.Value??new(),IsVerifiedFactory=profile.IsSuccessStatusCode&&profile.Value?.VerificationStatus=="Verified"};var a=await ApiClient.SendAsync<List<MachineAvailabilityViewModel>>(HttpMethod.Get,$"api/Machines/{id}/availability",cancellationToken:ct);if(a.IsSuccessStatusCode)p.Availability=a.Value??new();else p.AvailabilityUnavailable=true;return p;}
    private sealed record AvailabilityPayload(DateOnly StartDate,DateOnly EndDate,decimal AvailableHours,decimal PricePerHour){public static AvailabilityPayload From(MachineAvailabilityInputViewModel m)=>new(m.StartDate,m.EndDate,m.AvailableHours,m.PricePerHour);}
}
