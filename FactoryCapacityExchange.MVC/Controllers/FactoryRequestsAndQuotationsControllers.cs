using System.Net;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

[Authorize(Roles = "Factory")]
public sealed class FactoryRequestsController(IApiClient api, ILogger<FactoryRequestsController> logger) : FactoryControllerBase(api, logger)
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct)
    {
        try { var r=await ApiClient.SendAsync<List<ManufacturingRequestViewModel>>(HttpMethod.Get,"api/ManufacturingRequests",cancellationToken:ct); return View(new FactoryRequestListPageViewModel{Requests=r.Value??new(),Message=!r.IsSuccessStatusCode?"Eligible requests are temporarily unavailable.":null}); }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;} catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load eligible requests.");return View(new FactoryRequestListPageViewModel{Message="Eligible requests are temporarily unavailable."});}
    }
    [HttpGet] public async Task<IActionResult> Details(int id,CancellationToken ct)
    {
        var r=await ApiClient.SendAsync<ManufacturingRequestViewModel>(HttpMethod.Get,$"api/ManufacturingRequests/{id}",cancellationToken:ct);
        if(r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)return NotFound(); if(!r.IsSuccessStatusCode||r.Value is null){TempData["FactoryError"]="Request details are temporarily unavailable.";return RedirectToAction(nameof(Index));}
        var profile = await GetMyFactoryAsync(ct);
        return View(new FactoryRequestDetailsPageViewModel{Request=r.Value,CanSubmitQuotation=profile.IsSuccessStatusCode && profile.Value?.VerificationStatus=="Verified",Message=TempData["FactorySuccess"] as string ?? TempData["FactoryError"] as string});
    }
}
public sealed class FactoryRequestListPageViewModel { public List<ManufacturingRequestViewModel> Requests {get;set;}=new(); public string? Message{get;set;} }
public sealed class FactoryRequestDetailsPageViewModel { public ManufacturingRequestViewModel Request{get;set;}=new(); public bool CanSubmitQuotation{get;set;} public string? Message{get;set;} }

[Authorize(Roles = "Factory")]
public sealed class FactoryQuotationsController(IApiClient api, ILogger<FactoryQuotationsController> logger) : FactoryControllerBase(api, logger)
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct){try{var r=await ApiClient.SendAsync<List<FactoryQuotationViewModel>>(HttpMethod.Get,"api/Quotations",cancellationToken:ct);return View(new FactoryQuotationListPageViewModel{Quotations=r.Value??new(),Message=TempData["FactorySuccess"] as string ?? TempData["FactoryError"] as string ?? (!r.IsSuccessStatusCode ? "Your quotations are temporarily unavailable." : null),IsSuccess=TempData.ContainsKey("FactorySuccess")});}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Could not load Factory quotations.");return View(new FactoryQuotationListPageViewModel{Message=TempData["FactorySuccess"] as string ?? "Your quotations are temporarily unavailable.",IsSuccess=TempData.ContainsKey("FactorySuccess")});}}
    [HttpGet] public async Task<IActionResult> Create(int requestId,CancellationToken ct){var guard=await RequireVerifiedFactoryAsync(ct);if(guard is not null)return guard;var req=await ApiClient.SendAsync<ManufacturingRequestViewModel>(HttpMethod.Get,$"api/ManufacturingRequests/{requestId}",cancellationToken:ct);if(req.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)return NotFound();if(!req.IsSuccessStatusCode||req.Value is null){TempData["FactoryError"]="This request cannot currently be quoted.";return RedirectToAction("Index","FactoryRequests");}return View(new FactoryQuotationCreatePageViewModel{RequestId=requestId,Request=req.Value,Form=new()});}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Create(int requestId,[Bind(Prefix = "Form")] FactoryQuotationFormViewModel model,CancellationToken ct){var guard=await RequireVerifiedFactoryAsync(ct);if(guard is not null)return guard;if(!ModelState.IsValid)return await ShowCreate(requestId,model,ct);try{var r=await ApiClient.PostJsonAsync<QuotationCreatePayload,FactoryQuotationViewModel>("api/Quotations",new(requestId,model.Price,model.DeliveryDays,NormalizeOptional(model.Notes)),cancellationToken:ct);if(r.IsSuccessStatusCode){TempData["FactorySuccess"]="Quotation submitted.";return RedirectToAction(nameof(Index));}model.Message=FormatQuotationApiFailure(r.StatusCode,r.ErrorContent);}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Quotation submission failed.");model.Message="The API is temporarily unavailable.";}return await ShowCreate(requestId,model,ct);}
    [HttpGet] public async Task<IActionResult> Details(int id,CancellationToken ct){var r=await ApiClient.SendAsync<FactoryQuotationViewModel>(HttpMethod.Get,$"api/Quotations/{id}",cancellationToken:ct);if(r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)return NotFound();if(!r.IsSuccessStatusCode||r.Value is null)return RedirectToAction(nameof(Index));var profile=await GetMyFactoryAsync(ct);return View(new FactoryQuotationDetailsPageViewModel{Quotation=r.Value,CanEdit=profile.IsSuccessStatusCode&&profile.Value?.VerificationStatus=="Verified",Message=TempData["FactorySuccess"] as string ?? TempData["FactoryError"] as string});}
    [HttpGet] public async Task<IActionResult> Edit(int id,CancellationToken ct){var guard=await RequireVerifiedFactoryAsync(ct);if(guard is not null)return guard;var r=await ApiClient.SendAsync<FactoryQuotationViewModel>(HttpMethod.Get,$"api/Quotations/{id}",cancellationToken:ct);if(r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)return NotFound();if(!r.IsSuccessStatusCode||r.Value is null)return RedirectToAction(nameof(Index));if(r.Value.Status!="Pending")return RedirectToAction(nameof(Details),new{id});return View(new FactoryQuotationEditPageViewModel{Quotation=r.Value,Form=new(){Price=r.Value.Price,DeliveryDays=r.Value.DeliveryDays,Notes=r.Value.Notes}});}
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Edit(int id,FactoryQuotationFormViewModel model,CancellationToken ct){var guard=await RequireVerifiedFactoryAsync(ct);if(guard is not null)return guard;if(!ModelState.IsValid){var current=await GetQuotation(id,ct);if(current is null)return NotFound();return View(new FactoryQuotationEditPageViewModel{Quotation=current,Form=model});}try{var r=await ApiClient.SendAsync<FactoryQuotationViewModel>(HttpMethod.Put,$"api/Quotations/{id}",new QuotationUpdatePayload(model.Price,model.DeliveryDays,NormalizeOptional(model.Notes)),cancellationToken:ct);if(r.IsSuccessStatusCode){TempData["FactorySuccess"]="Quotation updated.";return RedirectToAction(nameof(Details),new{id});}model.Message=r.StatusCode==HttpStatusCode.Conflict?"This quotation can no longer be changed because its request is not open or its status changed.":"Quotation could not be updated.";}catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException){Logger.LogWarning(ex,"Quotation update failed.");model.Message="The API is temporarily unavailable.";}var q=await GetQuotation(id,ct);return q is null?NotFound():View(new FactoryQuotationEditPageViewModel{Quotation=q,Form=model});}
    private async Task<IActionResult> ShowCreate(int requestId,FactoryQuotationFormViewModel form,CancellationToken ct){var req=await ApiClient.SendAsync<ManufacturingRequestViewModel>(HttpMethod.Get,$"api/ManufacturingRequests/{requestId}",cancellationToken:ct);var page=new FactoryQuotationCreatePageViewModel{RequestId=requestId,Request=req.IsSuccessStatusCode?req.Value:null,Form=form};if(page.Request is null&&string.IsNullOrWhiteSpace(page.Form.Message))page.Form.Message="Request details could not be reloaded. Your entered quotation values are preserved.";return View("Create",page);}
    private static string FormatQuotationApiFailure(HttpStatusCode statusCode,string? errorContent)
    {
        var apiMessage=TryGetApiErrorMessage(errorContent);
        return statusCode switch
        {
            HttpStatusCode.Conflict => $"API conflict (HTTP 409): {(string.IsNullOrWhiteSpace(apiMessage) ? "This request is no longer open, already has an order, or already has a quotation from your factory." : apiMessage)}",
            HttpStatusCode.BadRequest => $"API validation error (HTTP 400): {(string.IsNullOrWhiteSpace(apiMessage) ? "Review the quotation values and try again." : apiMessage)}",
            HttpStatusCode.Forbidden => "API permission error (HTTP 403): your factory profile is not verified or cannot submit this quotation.",
            HttpStatusCode.NotFound => "API response (HTTP 404): this manufacturing request is no longer available for quotation.",
            HttpStatusCode.Unauthorized => "API response (HTTP 401): your sign-in session has expired. Sign in again and retry.",
            _ => $"Quotation submission failed. The API returned HTTP {(int)statusCode} ({statusCode})."
        };
    }

    private static string? TryGetApiErrorMessage(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        var text=content.Trim();
        try
        {
            using var document=JsonDocument.Parse(text);
            if (document.RootElement.ValueKind==JsonValueKind.Object)
            {
                var root=document.RootElement;
                foreach(var name in new[]{"detail","message","title"})
                    if(root.TryGetProperty(name,out var value)&&value.ValueKind==JsonValueKind.String&&!string.IsNullOrWhiteSpace(value.GetString()))
                        return LimitApiMessage(value.GetString()!);
                if(root.TryGetProperty("errors",out var errors)&&errors.ValueKind==JsonValueKind.Object)
                {
                    var messages=new List<string>();
                    foreach(var property in errors.EnumerateObject())
                    {
                        if(property.Value.ValueKind==JsonValueKind.Array)
                            foreach(var error in property.Value.EnumerateArray()) if(error.ValueKind==JsonValueKind.String&&!string.IsNullOrWhiteSpace(error.GetString())) messages.Add(error.GetString()!);
                    }
                    if(messages.Count>0)return LimitApiMessage(string.Join(" ",messages));
                }
            }
            return null;
        }
        catch(JsonException)
        {
            return LimitApiMessage(text);
        }
    }

    private static string LimitApiMessage(string message)
    {
        var safe=string.Concat(message.Where(character=>!char.IsControl(character)||character is '\r' or '\n' or '\t')).Trim();
        return safe.Length<=500?safe:safe[..500];
    }
    private async Task<FactoryQuotationViewModel?> GetQuotation(int id,CancellationToken ct){var r=await ApiClient.SendAsync<FactoryQuotationViewModel>(HttpMethod.Get,$"api/Quotations/{id}",cancellationToken:ct);return r.IsSuccessStatusCode?r.Value:null;}
    private sealed record QuotationCreatePayload(int RequestId,decimal Price,int DeliveryDays,string? Notes);
    private sealed record QuotationUpdatePayload(decimal Price,int DeliveryDays,string? Notes);
}
public sealed class FactoryQuotationListPageViewModel{public List<FactoryQuotationViewModel> Quotations{get;set;}=new();public string? Message{get;set;}public bool IsSuccess{get;set;}}
public sealed class FactoryQuotationDetailsPageViewModel{public FactoryQuotationViewModel Quotation{get;set;}=new();public bool CanEdit{get;set;}public string? Message{get;set;}}
public sealed class FactoryQuotationCreatePageViewModel{public int RequestId{get;set;}public ManufacturingRequestViewModel? Request{get;set;}public FactoryQuotationFormViewModel Form{get;set;}=new();}
public sealed class FactoryQuotationEditPageViewModel{public FactoryQuotationViewModel Quotation{get;set;}=new();public FactoryQuotationFormViewModel Form{get;set;}=new();}



