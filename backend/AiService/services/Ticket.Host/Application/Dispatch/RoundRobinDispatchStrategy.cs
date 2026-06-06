using Applications.InternalClient.Models;

namespace Ticket.Host.Application.Dispatch;

public class RoundRobinDispatchStrategy : ITicketDispatchStrategy
{
    private static readonly Dictionary<string, int> _lastIndexMap = new();

    public Task<Guid?> SelectAgentAsync(string appId, string ticketTitle, string ticketContent, List<ServiceEnabledMemberDto> enabledMembers, CancellationToken ct = default)
    {
        if (enabledMembers.Count == 0)
            return Task.FromResult<Guid?>(null);

        lock (_lastIndexMap)
        {
            if (!_lastIndexMap.TryGetValue(appId, out var lastIndex))
                lastIndex = -1;

            var nextIndex = (lastIndex + 1) % enabledMembers.Count;
            _lastIndexMap[appId] = nextIndex;

            return Task.FromResult<Guid?>(enabledMembers[nextIndex].MemberAccountId);
        }
    }
}
