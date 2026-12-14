using System.Net;

namespace FactoryCapacityExchange.MVC.Services;

public interface IApiClient
{
    Task<ApiResponse<TResponse>> PostJsonAsync<TRequest, TResponse>(
        string relativeUri,
        TRequest request,
        bool signOutOnUnauthorized = true,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<TResponse>> SendAsync<TResponse>(
        HttpMethod method,
        string relativeUri,
        object? request = null,
        bool signOutOnUnauthorized = true,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<TResponse>> PostMultipartAsync<TResponse>(
        string relativeUri,
        Stream fileStream,
        string fileName,
        string contentType,
        bool signOutOnUnauthorized = true,
        CancellationToken cancellationToken = default);

    Task<ApiFileResponse> GetFileAsync(
        string relativeUri,
        bool signOutOnUnauthorized = true,
        CancellationToken cancellationToken = default);
}

public sealed record ApiResponse<TResponse>(HttpStatusCode StatusCode, TResponse? Value, string? ErrorContent = null)
{
    public bool IsSuccessStatusCode => (int)StatusCode is >= 200 and <= 299;
}

public sealed record ApiFileResponse(HttpStatusCode StatusCode, byte[]? Content, string? ContentType, string? FileName)
{
    public bool IsSuccessStatusCode => (int)StatusCode is >= 200 and <= 299;
}

