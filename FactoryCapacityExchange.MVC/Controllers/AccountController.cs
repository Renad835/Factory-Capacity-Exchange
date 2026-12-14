using System.Security.Claims;
using System.Text.Json;
using System.Net;
using FactoryCapacityExchange.MVC.Models;
using FactoryCapacityExchange.MVC.Services;
using FactoryCapacityExchange.MVC.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FactoryCapacityExchange.MVC.Controllers;

public sealed class AccountController : Controller
{
    private readonly IApiClient _apiClient;

    public AccountController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null, bool expired = false)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", GetDashboardController(User.FindFirst("Role")?.Value));
        }

        ViewBag.SessionExpired = expired;
        ViewBag.AccountNotice = TempData["AccountNotice"];
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var result = await _apiClient.PostJsonAsync<object, LoginApiResponse>(
                "api/Auth/login",
                new { model.Email, model.Password },
                signOutOnUnauthorized: false,
                cancellationToken);

            if (result.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                ModelState.AddModelError(string.Empty, "The email address or password is incorrect.");
                return View(model);
            }

            var login = result.Value;
            if (!result.IsSuccessStatusCode || !IsValidLoginResponse(login))
            {
                ModelState.AddModelError(string.Empty, "Sign-in could not be completed. Please try again.");
                return View(model);
            }

            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim("UserId", login!.User!.UserId.ToString()),
                    new Claim("Name", login.User.Name!),
                    new Claim("Email", login.User.Email!),
                    new Claim("Role", login.User.Role!)
                },
                CookieAuthenticationDefaults.AuthenticationScheme,
                "Name",
                "Role");

            var properties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = login.ExpiresAtUtc
            };
            properties.StoreTokens(new[]
            {
                new AuthenticationToken { Name = "access_token", Value = login.AccessToken! },
                new AuthenticationToken { Name = "token_type", Value = login.TokenType! },
                new AuthenticationToken { Name = "expires_at", Value = login.ExpiresAtUtc.ToUniversalTime().ToString("O") }
            });

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                properties);

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            // Keep a valid local return URL; otherwise open the signed-in role dashboard.
            return RedirectToAction("Index", GetDashboardController(login!.User!.Role));
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "The API is currently unavailable. Please try again shortly.");
            return View(model);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            ModelState.AddModelError(string.Empty, "The API request timed out. Please try again.");
            return View(model);
        }
        catch (JsonException)
        {
            ModelState.AddModelError(string.Empty, "The API returned an unexpected sign-in response.");
            return View(model);
        }
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register(string? role = null)
    {
        var selectedRole = role is "Company" or "Factory" ? role : "Company";
        return View(new RegistrationViewModel { Role = selectedRole });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegistrationViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            var response = await _apiClient.PostJsonAsync<object, JsonElement>(
                "api/Users",
                new
                {
                    Name = model.Name.Trim(),
                    Email = model.Email.Trim(),
                    model.Password,
                    Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                    model.Role
                },
                signOutOnUnauthorized: false,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
                return View(model);
            }
            if (!response.IsSuccessStatusCode)
            {
                model.Message = response.StatusCode == HttpStatusCode.BadRequest
                    ? "Please review the information and try again."
                    : "We couldn't create your account. Please try again shortly.";
                return View(model);
            }

            TempData["AccountNotice"] = "Your account was created. Sign in to continue.";
            return RedirectToAction(nameof(Login));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (HttpRequestException) { model.Message = "The API is currently unavailable. Please try again shortly."; return View(model); }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { model.Message = "The request timed out. Please try again."; return View(model); }
        catch (JsonException) { model.Message = "The API returned an unexpected response. Please try again."; return View(model); }
    }
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private static string GetDashboardController(string? role) => role switch
    {
        "Admin" => "AdminDashboard",
        "Company" => "CompanyDashboard",
        "Factory" => "FactoryDashboard",
        _ => "Home"
    };

    private static bool IsValidLoginResponse(LoginApiResponse? login)
    {
        return !string.IsNullOrWhiteSpace(login?.AccessToken) &&
               string.Equals(login.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase) &&
               login.ExpiresAtUtc > DateTimeOffset.UtcNow &&
               login.User is { UserId: > 0 } user &&
               !string.IsNullOrWhiteSpace(user.Name) &&
               !string.IsNullOrWhiteSpace(user.Email) &&
               user.Role is "Admin" or "Company" or "Factory";
    }
}



