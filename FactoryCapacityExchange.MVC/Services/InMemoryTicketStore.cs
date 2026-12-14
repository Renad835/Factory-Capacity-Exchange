using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;

namespace FactoryCapacityExchange.MVC.Services;

public sealed class InMemoryTicketStore : ITicketStore
{
    private const string CacheKeyPrefix = "mvc-auth-ticket:";
    private readonly IMemoryCache _cache;

    public InMemoryTicketStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var ticketId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _cache.Set(
            GetCacheKey(ticketId),
            ticket,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpiration = ticket.Properties.ExpiresUtc ?? DateTimeOffset.UtcNow.AddMinutes(30)
            });

        return Task.FromResult(ticketId);
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        _cache.Set(
            GetCacheKey(key),
            ticket,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpiration = ticket.Properties.ExpiresUtc ?? DateTimeOffset.UtcNow.AddMinutes(30)
            });

        return Task.CompletedTask;
    }

    public Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        if (!_cache.TryGetValue(GetCacheKey(key), out AuthenticationTicket? ticket))
        {
            return Task.FromResult<AuthenticationTicket?>(null);
        }

        if (ticket?.Properties.ExpiresUtc is { } expiresUtc && expiresUtc <= DateTimeOffset.UtcNow)
        {
            _cache.Remove(GetCacheKey(key));
            return Task.FromResult<AuthenticationTicket?>(null);
        }

        return Task.FromResult(ticket);
    }

    public Task RemoveAsync(string key)
    {
        _cache.Remove(GetCacheKey(key));
        return Task.CompletedTask;
    }

    private static string GetCacheKey(string ticketId) => $"{CacheKeyPrefix}{ticketId}";
}
