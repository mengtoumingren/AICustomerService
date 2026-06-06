using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Frameworks.Redis;

public static class DistributedCacheExtensions
{
    /// <summary>
    /// Set once during startup by AddRedisInfrastructure so that cache
    /// operation failures are logged without requiring every caller to
    /// pass an ILogger explicitly.
    /// </summary>
    internal static ILoggerFactory? LoggerFactory { get; set; }

    private static ILogger Logger => (LoggerFactory ?? NullLoggerFactory.Instance).CreateLogger("Frameworks.Redis.Cache");

    public static async Task<T?> GetJsonAsync<T>(
        this IDistributedCache cache,
        string key,
        JsonSerializerOptions? jsonSerializerOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            var payload = await cache.GetStringAsync(key, cancellationToken);
            if (string.IsNullOrWhiteSpace(payload))
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(payload, jsonSerializerOptions);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogWarning(ex, "Redis cache read failed for key {CacheKey}.", key);
            return default;
        }
    }

    public static async Task SetJsonAsync<T>(
        this IDistributedCache cache,
        string key,
        T value,
        DistributedCacheEntryOptions? entryOptions = null,
        JsonSerializerOptions? jsonSerializerOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            var payload = JsonSerializer.Serialize(value, jsonSerializerOptions);
            await cache.SetStringAsync(key, payload, entryOptions ?? new DistributedCacheEntryOptions(), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogWarning(ex, "Redis cache write failed for key {CacheKey}.", key);
        }
    }

    public static async Task<string?> GetStringSafeAsync(
        this IDistributedCache cache,
        string key,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            return await cache.GetStringAsync(key, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogWarning(ex, "Redis cache read failed for key {CacheKey}.", key);
            return null;
        }
    }
}