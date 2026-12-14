using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using FactoryCapacityExchange.MVC.Filters;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace FactoryCapacityExchange.MVC.Services;

public sealed class ApiClient : IApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ApiClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<ApiResponse<TResponse>> PostJsonAsync<TRequest, TResponse>(
        string relativeUri,
        TRequest request,
        bool signOutOnUnauthorized = true,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<TResponse>(
            HttpMethod.Post,
            relativeUri,
            request,
            signOutOnUnauthorized,
            cancellationToken);
    }

    public async Task<ApiResponse<TResponse>> SendAsync<TResponse>(
        HttpMethod method,
        string relativeUri,
        object? request = null,
        bool signOutOnUnauthorized = true,
        CancellationToken cancellationToken = default)
    {
        EnsureRelativeUri(relativeUri);
        using var message = new HttpRequestMessage(method, relativeUri);
        if (request is not null)
        {
            message.Content = JsonContent.Create(request);
        }

        using var response = await SendAuthenticatedAsync(message, signOutOnUnauthorized, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            return new ApiResponse<TResponse>(response.StatusCode, default, LimitErrorContent(errorContent));
        }

        if (response.Content.Headers.ContentLength == 0)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            return new ApiResponse<TResponse>(response.StatusCode, default, LimitErrorContent(errorContent));
        }

        var value = await response.Content.ReadFromJsonAsync<TResponse>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            cancellationToken);

        return new ApiResponse<TResponse>(response.StatusCode, value);
    }

    public async Task<ApiResponse<TResponse>> PostMultipartAsync<TResponse>(
        string relativeUri,
        Stream fileStream,
        string fileName,
        string contentType,
        bool signOutOnUnauthorized = true,
        CancellationToken cancellationToken = default)
    {
        EnsureRelativeUri(relativeUri);
        using var message = new HttpRequestMessage(HttpMethod.Post, relativeUri);
        using var multipart = new MultipartFormDataContent();
        var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        multipart.Add(fileContent, "file", Path.GetFileName(fileName));
        message.Content = multipart;

        using var response = await SendAuthenticatedAsync(message, signOutOnUnauthorized, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            return new ApiResponse<TResponse>(response.StatusCode, default, LimitErrorContent(errorContent));
        }

        if (response.Content.Headers.ContentLength == 0)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            return new ApiResponse<TResponse>(response.StatusCode, default, LimitErrorContent(errorContent));
        }

        var value = await response.Content.ReadFromJsonAsync<TResponse>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
        return new ApiResponse<TResponse>(response.StatusCode, value);
    }

    public async Task<ApiFileResponse> GetFileAsync(
        string relativeUri,
        bool signOutOnUnauthorized = true,
        CancellationToken cancellationToken = default)
    {
        EnsureRelativeUri(relativeUri);
        using var message = new HttpRequestMessage(HttpMethod.Get, relativeUri);
        using var response = await SendAuthenticatedAsync(message, signOutOnUnauthorized, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return new ApiFileResponse(response.StatusCode, null, null, null);
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var disposition = response.Content.Headers.ContentDisposition;
        var fileName = disposition?.FileNameStar ?? disposition?.FileName;
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            fileName = Path.GetFileName(fileName.Trim('"'));
        }

        return new ApiFileResponse(
            response.StatusCode,
            bytes,
            response.Content.Headers.ContentType?.MediaType,
            fileName);
    }

    private async Task<HttpResponseMessage> SendAuthenticatedAsync(
        HttpRequestMessage message,
        bool signOutOnUnauthorized,
        CancellationToken cancellationToken)
    {
        var context = _httpContextAccessor.HttpContext;
        string? accessToken = null;
        if (context?.User.Identity?.IsAuthenticated == true)
        {
            accessToken = await context.GetTokenAsync(CookieAuthenticationDefaults.AuthenticationScheme, "access_token");
            var tokenType = await context.GetTokenAsync(CookieAuthenticationDefaults.AuthenticationScheme, "token_type");
            if (!string.IsNullOrWhiteSpace(accessToken))
            {
                message.Headers.Authorization = new AuthenticationHeaderValue(
                    string.IsNullOrWhiteSpace(tokenType) ? "Bearer" : tokenType,
                    accessToken);
            }
        }

        var response = await _httpClient.SendAsync(message, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized &&
            signOutOnUnauthorized && !string.IsNullOrWhiteSpace(accessToken) && context is not null)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Items[ExpiredApiTicketFilter.ExpiredTicketItemKey] = true;
        }

        return response;
    }

    private static string? LimitErrorContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        var trimmed = content.Trim();
        return trimmed.Length <= 4000 ? trimmed : trimmed[..4000];
    }

    private static void EnsureRelativeUri(string relativeUri)
    {
        if (Uri.TryCreate(relativeUri, UriKind.Absolute, out _))
        {
            throw new ArgumentException("API paths must be relative to the configured API base URL.", nameof(relativeUri));
        }
    }
}

