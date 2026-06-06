using Ticket.InternalClient.Models;

namespace Ticket.InternalClient;

public interface ITicketInternalClient
{
    Task<PagedResultDto<TicketListItemDto>?> GetPendingDispatchAsync(string appId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task AutoDispatchAsync(string appId, CancellationToken cancellationToken = default);
    Task<TicketDto?> GetByNumberAsync(string ticketNumber, string? customerId = null, CancellationToken cancellationToken = default);
    Task<TicketDto?> CreateAsync(CreateTicketDto dto, CancellationToken cancellationToken = default);
}
