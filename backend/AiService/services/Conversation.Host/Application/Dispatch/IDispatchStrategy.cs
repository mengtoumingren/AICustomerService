namespace Conversation.Host.Application.Dispatch;

public interface IDispatchStrategy
{
    Task<string?> SelectAgentAsync(string appId, CancellationToken ct = default);
}
