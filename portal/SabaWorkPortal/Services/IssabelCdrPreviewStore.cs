using Microsoft.Extensions.Caching.Memory;

namespace SabaWorkPortal.Services;

/// <summary>Short-lived, tenant-bound storage for a CSV awaiting explicit import confirmation.</summary>
public sealed class IssabelCdrPreviewStore(IMemoryCache cache)
{
    public string Save(int companyId, byte[] content)
    {
        var token = Guid.NewGuid().ToString("N");
        cache.Set(Key(companyId, token), content, TimeSpan.FromMinutes(15));
        return token;
    }

    public bool TryTake(int companyId, string token, out byte[] content)
    {
        var key = Key(companyId, token);
        if (cache.TryGetValue(key, out byte[]? value) && value is not null)
        {
            cache.Remove(key);
            content = value;
            return true;
        }
        content = [];
        return false;
    }

    private static string Key(int companyId, string token) => $"issabel-cdr-preview:{companyId}:{token}";
}
