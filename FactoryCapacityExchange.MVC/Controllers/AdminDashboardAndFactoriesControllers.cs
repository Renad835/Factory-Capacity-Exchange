using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles="Admin")]
public abstract class AdminControllerBase(IApiClient apiClient, ILogger logger) : Controller
{
    protected IApiClient ApiClient { get; }=apiClient; protected ILogger Logger { get; }=logger;
    protected async Task<bool> LoadAsync<T>(string path, Action<List<T>> assign, Action<bool> setUnavailable, CancellationToken ct)
    {
        try { var result=await ApiClient.SendAsync<List<T>>(HttpMethod.Get,path,cancellationToken:ct); if(!result.IsSuccessStatusCode||result.Value is null){setUnavailable(true);return false;} assign(result.Value);setUnavailable(false);return true; }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}
        catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Admin page could not load API resource {Path}.",path);setUnavailable(true);return false;}
    }
    protected static int? CurrentUserId(System.Security.Claims.ClaimsPrincipal user)=>int.TryParse(user.FindFirst("UserId")?.Value,out var id)?id:null;
}

[Authorize(Roles="Admin")]
public sealed class AdminDashboardController(IApiClient apiClient,ILogger<AdminDashboardController> logger):AdminControllerBase(apiClient,logger)
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct)
    {
        var vm=new FactoryCapacityExchange.MVC.ViewModels.AdminDashboardViewModel();
        await LoadAsync<FactoryCapacityExchange.MVC.ViewModels.AdminUserViewModel>("api/Users",v=>vm.Users=v,v=>vm.UsersUnavailable=v,ct);
        await LoadAsync<FactoryCapacityExchange.MVC.ViewModels.CompanyDto>("api/Companies",v=>vm.Companies=v,v=>vm.CompaniesUnavailable=v,ct);
        await LoadAsync<FactoryCapacityExchange.MVC.ViewModels.FactoryDto>("api/Factories",v=>vm.Factories=v,v=>vm.FactoriesUnavailable=v,ct);
        await LoadAsync<FactoryCapacityExchange.MVC.ViewModels.ManufacturingRequestDto>("api/ManufacturingRequests",v=>vm.Requests=v,v=>vm.RequestsUnavailable=v,ct);
        await LoadAsync<FactoryCapacityExchange.MVC.ViewModels.QuotationViewModel>("api/Quotations",v=>vm.Quotations=v,v=>vm.QuotationsUnavailable=v,ct);
        await LoadAsync<FactoryCapacityExchange.MVC.ViewModels.OrderViewModel>("api/Orders",v=>vm.Orders=v,v=>vm.OrdersUnavailable=v,ct);
        return View(vm);
    }
}

[Authorize(Roles="Admin")]
public sealed class AdminFactoriesController(IApiClient apiClient,ILogger<AdminFactoriesController> logger):AdminControllerBase(apiClient,logger)
{
    [HttpGet] public async Task<IActionResult> Pending(CancellationToken ct)
    {
        try { var r=await ApiClient.SendAsync<List<FactoryCapacityExchange.MVC.ViewModels.FactoryDto>>(HttpMethod.Get,"api/Factories/pending",cancellationToken:ct); return View(new FactoryCapacityExchange.MVC.ViewModels.AdminFactoryListViewModel{Factories=r.Value??new(),Message=!r.IsSuccessStatusCode?"Pending factories are unavailable.":TempData["AdminMessage"] as string}); }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;} catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load pending factory profiles.");return View(new FactoryCapacityExchange.MVC.ViewModels.AdminFactoryListViewModel{Message="Pending factories are temporarily unavailable."});}
    }
    [HttpGet] public async Task<IActionResult> Details(int id,CancellationToken ct)
    {
        var r=await ApiClient.SendAsync<FactoryCapacityExchange.MVC.ViewModels.FactoryDto>(HttpMethod.Get,$"api/Factories/{id}",cancellationToken:ct); if(r.StatusCode==System.Net.HttpStatusCode.NotFound)return NotFound(); if(!r.IsSuccessStatusCode||r.Value is null){TempData["AdminMessage"]="Factory details are temporarily unavailable.";return RedirectToAction(nameof(Pending));}return View(new FactoryCapacityExchange.MVC.ViewModels.AdminFactoryDetailsViewModel{Factory=r.Value,Message=TempData["AdminMessage"] as string});
    }
    [HttpPost,ValidateAntiForgeryToken] public Task<IActionResult> Approve(int id,CancellationToken ct)=>SetVerification(id,"Verified",ct);
    [HttpPost,ValidateAntiForgeryToken] public Task<IActionResult> Reject(int id,CancellationToken ct)=>SetVerification(id,"Rejected",ct);
    private async Task<IActionResult> SetVerification(int id,string status,CancellationToken ct)
    {
        try
        {
            var current=await ApiClient.SendAsync<FactoryCapacityExchange.MVC.ViewModels.FactoryDto>(HttpMethod.Get,$"api/Factories/{id}",cancellationToken:ct);
            if(current.StatusCode==System.Net.HttpStatusCode.NotFound)return NotFound();
            if(!current.IsSuccessStatusCode||current.Value is null){TempData["AdminMessage"]="Could not confirm the current verification status.";return RedirectToAction(nameof(Details),new{id});}
            if(current.Value.VerificationStatus!="Pending"){TempData["AdminMessage"]="A decision is available only while the factory is Pending.";return RedirectToAction(nameof(Details),new{id});}
            var updated=await ApiClient.SendAsync<FactoryCapacityExchange.MVC.ViewModels.FactoryDto>(HttpMethod.Patch,$"api/Factories/{id}/verification",new VerificationPayload(status),cancellationToken:ct);
            TempData["AdminMessage"]=updated.IsSuccessStatusCode?$"Factory status changed to {status}.":updated.StatusCode==System.Net.HttpStatusCode.NotFound?"Factory not found.":"The verification decision could not be saved.";
        }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;} catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not set verification status for factory {FactoryId}.",id);TempData["AdminMessage"]="The API is temporarily unavailable. The decision was not confirmed.";}
        return RedirectToAction(nameof(Details),new{id});
    }
    private sealed record VerificationPayload(string VerificationStatus);
}
