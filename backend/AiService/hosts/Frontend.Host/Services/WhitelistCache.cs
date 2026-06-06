using System.Collections.Concurrent;

namespace Frontend.Host.Services;

public class WhitelistCache
{
    private readonly ConcurrentDictionary<string, string[]> _cache = new();
    private const string CacheKey = "allowed-framing-domains";
    private static readonly string[] DefaultDomains = ["'self'"];
    private string[] _defaultDomains = DefaultDomains;

    public WhitelistCache(IConfiguration configuration)
    {
        var configured = configuration.GetSection("WhitelistCache:DefaultDomains").Get<string[]>();
        if (configured is { Length: > 0 })
            _defaultDomains = [.. configured];
    }

    public string[] GetDomains()
    {
        return _cache.TryGetValue(CacheKey, out var domains) && domains.Length > 0
            ? domains
            : _defaultDomains;
    }

    public void SetDomains(string[] domains)
    {
        if (domains.Length == 0)
        {
            _cache.TryRemove(CacheKey, out _);
            return;
        }
        var merged = new HashSet<string>(domains, StringComparer.OrdinalIgnoreCase) { "'self'" };
        _cache[CacheKey] = merged.ToArray();
    }
}
