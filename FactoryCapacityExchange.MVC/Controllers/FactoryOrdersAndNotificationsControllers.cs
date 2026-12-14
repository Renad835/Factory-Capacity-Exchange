using System.Net;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles = "Factory")]
public sealed class FactoryOrdersController(IApiClient api, ILogger<FactoryOrdersController> logger) : FactoryControllerBase(api, logger)
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct){try{var r=await ApiClient.SendAsync<List<FactoryOrderViewModel>>(HttpMethod.Get,"api/Orders",cancellationToken:ct);return View(new FactoryOrderListPageViewModel{Orders=(r.Value??new()).OrderByDescending(x=>x.OrderDate).ToList(),Message=!r.IsSuccessStatusCode?"Orders are temporarily unavailable.":null});}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load Factory orders.");return View(new FactoryOrderListPageViewModel{Message="Orders are temporarily unavailable."});}}
    [HttpGet] public async Task<IActionResult> Details(int id,CancellationToken ct){var r=await ApiClient.SendAsync<FactoryOrderViewModel>(HttpMethod.Get,$"api/Orders/{id}",cancellationToken:ct);if(r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)return NotFound();if(!r.IsSuccessStatusCode||r.Value is null){TempData["FactoryError"]="Order details are unavailable.";return RedirectToAction(nameof(Index));}var page=new FactoryOrderDetailsViewModel{Order=r.Value};try{var h=await ApiClient.SendAsync<List<OrderHistoryViewModel>>(HttpMethod.Get,$"api/Orders/{id}/history",cancellationToken:ct);if(h.IsSuccessStatusCode)page.History=(h.Value??new()).OrderBy(x=>x.UpdatedAt).ThenBy(x=>x.StatusHistoryId).ToList();else page.HistoryUnavailable=true;}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load Factory order history.");page.HistoryUnavailable=true;}page.Message=TempData["FactorySuccess"] as string??TempData["FactoryError"] as string;return View(page);}
    [HttpPost,ValidateAntiForgeryToken] public Task<IActionResult> StartWork(int id,CancellationToken ct)=>ChangeStatus(id,"InProgress",null,ct);
    [HttpPost,ValidateAntiForgeryToken] public Task<IActionResult> MarkReady(int id,CancellationToken ct)=>ChangeStatus(id,"ReadyForDelivery",null,ct);
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Cancel(int id,FactoryOrderCancellationViewModel model,CancellationToken ct){if(!ModelState.IsValid||string.IsNullOrWhiteSpace(model.Reason)){TempData["FactoryError"]="A cancellation reason is required (maximum 450 characters).";return RedirectToAction(nameof(Details),new{id});}return await ChangeStatus(id,"Cancelled",model.Reason.Trim(),ct);}
    private async Task<IActionResult> ChangeStatus(int id,string status,string? notes,CancellationToken ct){try{var r=await ApiClient.SendAsync<FactoryOrderViewModel>(HttpMethod.Patch,$"api/Orders/{id}/status",new StatusPayload(status,notes),cancellationToken:ct);TempData[r.IsSuccessStatusCode?"FactorySuccess":"FactoryError"]=r.IsSuccessStatusCode?$"Order status changed to {status}.":r.StatusCode==HttpStatusCode.Conflict?"The order state changed or this transition is not allowed.":"Order status could not be changed.";}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not change Order {OrderId} status.",id);TempData["FactoryError"]="The API is unavailable. The status change was not confirmed.";}return RedirectToAction(nameof(Details),new{id});}
    private sealed record StatusPayload(string Status,string? Notes);
}
public sealed class FactoryOrderListPageViewModel{public List<FactoryOrderViewModel> Orders{get;set;}=new();public string? Message{get;set;}}
public sealed class FactoryOrderCancellationViewModel{[Required, StringLength(450,ErrorMessage="Reason cannot exceed 450 characters.")] public string Reason{get;set;}=string.Empty;}

[Authorize(Roles = "Factory")]
public sealed class FactoryNotificationsController(IApiClient api,ILogger<FactoryNotificationsController> logger) : FactoryControllerBase(api,logger)
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct){try{var r=await ApiClient.SendAsync<List<FactoryNotificationViewModel>>(HttpMethod.Get,"api/Notifications",cancellationToken:ct);return View(new FactoryNotificationListPageViewModel{Notifications=(r.Value??new()).OrderByDescending(n=>n.CreatedAt).ToList(),Message=!r.IsSuccessStatusCode?"Notifications are temporarily unavailable.":null});}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load Factory notifications.");return View(new FactoryNotificationListPageViewModel{Message="Notifications are temporarily unavailable."});}}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> MarkRead(int id,CancellationToken ct){try{var r=await ApiClient.SendAsync<object>(HttpMethod.Patch,$"api/Notifications/{id}/read",cancellationToken:ct);TempData[r.IsSuccessStatusCode?"FactorySuccess":"FactoryError"]=r.IsSuccessStatusCode?"Notification marked as read.":r.StatusCode==HttpStatusCode.NotFound?"Notification not found.":"Could not update notification.";}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not mark notification read.");TempData["FactoryError"]="The API is temporarily unavailable.";}return RedirectToAction(nameof(Index));}
}
public sealed class FactoryNotificationListPageViewModel{public List<FactoryNotificationViewModel> Notifications{get;set;}=new();public string? Message{get;set;}}

