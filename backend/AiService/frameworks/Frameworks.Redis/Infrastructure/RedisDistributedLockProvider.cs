using Frameworks.Redis.Abstractions;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Frameworks.Redis.Infrastructure;

public sealed class RedisDistributedLockProvider : IDistributedLockProvider
{
    private static readonly LuaScript ReleaseScript = LuaScript.Prepare(
        "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end");

    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly ILogger<RedisDistributedLockProvider> _logger;
    private readonly string _keyPrefix;

    public RedisDistributedLockProvider(IConnectionMultiplexer connectionMultiplexer, ILogger<RedisDistributedLockProvider> logger, string? keyPrefix = null)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _logger = logger;
        _keyPrefix = string.IsNullOrWhiteSpace(keyPrefix) ? string.Empty : $"{keyPrefix.TrimEnd(':')}:";
    }

    public async ValueTask<IAsyncDisposable?> TryAcquireAsync(string resource, TimeSpan expiry, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);

        if (expiry <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(expiry));
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var database = _connectionMultiplexer.GetDatabase();
            var lockKey = $"{_keyPrefix}dist-lock:{resource}";
            var lockValue = $"{Environment.MachineName}:{Guid.NewGuid():N}";
            var acquired = await database.StringSetAsync(lockKey, lockValue, expiry, When.NotExists);

            return acquired
                ? new RedisDistributedLockHandle(database, lockKey, lockValue)
                : null;
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogWarning(ex, "Redis connection failed while acquiring lock for {Resource}. Falling back to no-op.", resource);
            return null;
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error while acquiring lock for {Resource}. Falling back to no-op.", resource);
            return null;
        }
    }

    private sealed class RedisDistributedLockHandle : IAsyncDisposable
    {
        private readonly IDatabase _database;
        private readonly RedisKey _lockKey;
        private readonly RedisValue _lockValue;
        private int _disposed;

        public RedisDistributedLockHandle(IDatabase database, RedisKey lockKey, RedisValue lockValue)
        {
            _database = database;
            _lockKey = lockKey;
            _lockValue = lockValue;
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1)
            {
                return;
            }

            await _database.ScriptEvaluateAsync(
                ReleaseScript.ExecutableScript,
                [_lockKey],
                [_lockValue]);
        }
    }
}