using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace FactoryCapacityExchange.MVC.Controllers;

[Microsoft.AspNetCore.Authorization.Authorize(Roles="Admin")]
public sealed class AdminUsersController(IApiClient apiClient,ILogger<AdminUsersController> logger):AdminControllerBase(apiClient,logger)
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct)
    {
        try{var r=await ApiClient.SendAsync<List<AdminUserViewModel>>(HttpMethod.Get,"api/Users",cancellationToken:ct);return View(new AdminUserListViewModel{Users=r.Value??new(),Message=!r.IsSuccessStatusCode?"Users are temporarily unavailable.":null});}
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load Admin user list.");return View(new AdminUserListViewModel{Message="Users are temporarily unavailable."});}
    }
    [HttpGet] public async Task<IActionResult> Details(int id,CancellationToken ct)
    {
        var r=await ApiClient.SendAsync<AdminUserViewModel>(HttpMethod.Get,$"api/Users/{id}",cancellationToken:ct);if(r.StatusCode==HttpStatusCode.NotFound)return NotFound();if(!r.IsSuccessStatusCode||r.Value is null){TempData["AdminUserMessage"]="User details are temporarily unavailable.";return RedirectToAction(nameof(Index));}return View(new AdminUserDetailsViewModel{User=r.Value,IsCurrentAdmin=CurrentUserId(User)==r.Value.UserId,Message=TempData["AdminUserMessage"] as string});
    }
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id,CancellationToken ct)
    {
        if(CurrentUserId(User)==id){TempData["AdminUserMessage"]="You cannot delete the currently signed-in Admin account from this session.";return RedirectToAction(nameof(Details),new{id});}
        try{var r=await ApiClient.SendAsync<object>(HttpMethod.Delete,$"api/Users/{id}",cancellationToken:ct);if(r.IsSuccessStatusCode)return RedirectToAction(nameof(Index));TempData["AdminUserMessage"]=r.StatusCode==HttpStatusCode.NotFound?"User not found.":r.StatusCode==HttpStatusCode.Conflict?"This user has related company, factory, notification, or message records and cannot be deleted.":"User could not be deleted.";}
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not delete user {UserId}.",id);TempData["AdminUserMessage"]="The API is temporarily unavailable. The deletion was not confirmed.";}
        return RedirectToAction(nameof(Details),new{id});
    }
}

[Microsoft.AspNetCore.Authorization.Authorize(Roles="Admin")]
public sealed class AdminMonitoringController(IApiClient apiClient,ILogger<AdminMonitoringController> logger):AdminControllerBase(apiClient,logger)
{
    [HttpGet] public async Task<IActionResult> Companies(CancellationToken ct)=>await List<CompanyDto>("api/Companies",nameof(Companies),ct);
    [HttpGet] public async Task<IActionResult> Requests(CancellationToken ct)=>await List<ManufacturingRequestDto>("api/ManufacturingRequests",nameof(Requests),ct);
    [HttpGet] public async Task<IActionResult> Quotations(CancellationToken ct)=>await List<QuotationViewModel>("api/Quotations",nameof(Quotations),ct);
    [HttpGet] public async Task<IActionResult> Orders(CancellationToken ct)=>await List<OrderViewModel>("api/Orders",nameof(Orders),ct);

    [HttpGet] public async Task<IActionResult> RequestDetails(int id,CancellationToken ct){var r=await ApiClient.SendAsync<ManufacturingRequestDto>(HttpMethod.Get,$"api/ManufacturingRequests/{id}",cancellationToken:ct);if(r.StatusCode==HttpStatusCode.NotFound)return NotFound();if(!r.IsSuccessStatusCode||r.Value is null)return await Failure(nameof(Requests),"Request details are temporarily unavailable.");return View(r.Value);}
    [HttpGet] public async Task<IActionResult> QuotationDetails(int id,CancellationToken ct){var r=await ApiClient.SendAsync<QuotationViewModel>(HttpMethod.Get,$"api/Quotations/{id}",cancellationToken:ct);if(r.StatusCode==HttpStatusCode.NotFound)return NotFound();if(!r.IsSuccessStatusCode||r.Value is null)return await Failure(nameof(Quotations),"Quotation details are temporarily unavailable.");return View(r.Value);}
    [HttpGet] public async Task<IActionResult> OrderDetails(int id,CancellationToken ct)
    {
        var r=await ApiClient.SendAsync<OrderViewModel>(HttpMethod.Get,$"api/Orders/{id}",cancellationToken:ct);if(r.StatusCode==HttpStatusCode.NotFound)return NotFound();if(!r.IsSuccessStatusCode||r.Value is null)return await Failure(nameof(Orders),"Order details are temporarily unavailable.");var vm=new AdminOrderDetailsViewModel{Order=r.Value};try{var h=await ApiClient.SendAsync<List<OrderStatusHistoryViewModel>>(HttpMethod.Get,$"api/Orders/{id}/history",cancellationToken:ct);if(h.IsSuccessStatusCode)vm.History=(h.Value??new()).OrderBy(x=>x.UpdatedAt).ThenBy(x=>x.StatusHistoryId).ToList();else vm.HistoryUnavailable=true;}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load Admin order history for {OrderId}.",id);vm.HistoryUnavailable=true;}return View(vm);
    }
    private async Task<IActionResult> List<T>(string path,string view,CancellationToken ct){try{var r=await ApiClient.SendAsync<List<T>>(HttpMethod.Get,path,cancellationToken:ct);return View(view,new AdminListPageViewModel<T>{Items=r.Value??new(),Message=!r.IsSuccessStatusCode?"Data is temporarily unavailable.":null});}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load Admin monitoring resource {Path}.",path);return View(view,new AdminListPageViewModel<T>{Message="Data is temporarily unavailable."});}}
    private Task<IActionResult> Failure(string action,string message){TempData["AdminMonitorMessage"]=message;return Task.FromResult<IActionResult>(RedirectToAction(action)!);}
}
