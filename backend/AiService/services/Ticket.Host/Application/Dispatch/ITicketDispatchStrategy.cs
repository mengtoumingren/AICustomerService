using Applications.InternalClient.Models;

namespace Ticket.Host.Application.Dispatch;

public interface ITicketDispatchStrategy
{
    Task<Guid?> SelectAgentAsync(
        string appId,
        string ticketTitle,
        string ticketContent,
        List<ServiceEnabledMemberDto> enabledMembers,
        CancellationToken ct = default);
}
