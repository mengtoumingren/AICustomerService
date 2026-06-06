namespace Frameworks.Redis.Abstractions;

public interface IDistributedLockProvider
{
    ValueTask<IAsyncDisposable?> TryAcquireAsync(string resource, TimeSpan expiry, CancellationToken cancellationToken = default);
}