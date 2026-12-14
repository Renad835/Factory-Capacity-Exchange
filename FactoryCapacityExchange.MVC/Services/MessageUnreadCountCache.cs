using Microsoft.Extensions.Caching.Memory;

namespace FactoryCapacityExchange.MVC.Services;

public static class MessageUnreadCountCache
{
    private const string CacheKeyPrefix = "fce:message-unread-count";

    public static string GetKey(string role, int userId) => $"{CacheKeyPrefix}:{role}:{userId}";

    public static void Invalidate(IMemoryCache cache, string? role, int? userId)
    {
        if (userId.HasValue && (role is "Company" or "Factory"))
        {
            cache.Remove(GetKey(role, userId.Value));
        }
    }
}
