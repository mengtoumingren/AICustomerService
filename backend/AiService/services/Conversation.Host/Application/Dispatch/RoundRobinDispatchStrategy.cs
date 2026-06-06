using Applications.InternalClient;
using Applications.InternalClient.Models;

namespace Conversation.Host.Application.Dispatch;

public class RoundRobinDispatchStrategy : IDispatchStrategy
{
    private static readonly Dictionary<string, int> _lastIndexMap = new();
    private readonly IApplicationsInternalClient _applicationsClient;

    public RoundRobinDispatchStrategy(IApplicationsInternalClient applicationsClient)
    {
        _applicationsClient = applicationsClient;
    }

    public async Task<string?> SelectAgentAsync(string appId, CancellationToken ct = default)
    {
        var members = await _applicationsClient.GetCustomerServiceEnabledMembersAsync(appId);
        if (members == null || members.Count == 0)
            return null;

        var selectedIndex = GetNextRoundRobinIndex(appId, members.Count);
        return members[selectedIndex].MemberAccountId.ToString();
    }

    private static int GetNextRoundRobinIndex(string appId, int count)
    {
        lock (_lastIndexMap)
        {
            if (!_lastIndexMap.TryGetValue(appId, out var lastIndex))
                lastIndex = -1;

            var nextIndex = (lastIndex + 1) % count;
            _lastIndexMap[appId] = nextIndex;
            return nextIndex;
        }
    }
}
