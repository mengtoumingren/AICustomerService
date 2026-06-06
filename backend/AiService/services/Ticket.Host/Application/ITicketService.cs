using Ticket.Host.Application.Dtos;
using Ticket.Host.Domain.Enums;

namespace Ticket.Host.Application;

public interface ITicketService
{
    Task<TicketDto> CreateTicketAsync(CreateTicketDto dto, CancellationToken ct = default);
    Task<TicketDto?> GetTicketAsync(Guid ticketId, CancellationToken ct = default);
    Task<TicketDto?> GetTicketByNumberAsync(string ticketNumber, string? customerId = null, CancellationToken ct = default);
    Task<PagedResultDto<TicketListItemDto>> ListTicketsAsync(string appId, TicketStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResultDto<TicketListItemDto>> ListAgentTicketsAsync(string appId, string agentUserId, TicketStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResultDto<TicketListItemDto>> ListPendingDispatchTicketsAsync(string appId, int page, int pageSize, CancellationToken ct = default);

    Task<TicketDto> AcceptTicketAsync(Guid ticketId, string agentUserId, CancellationToken ct = default);
    Task<TicketDto> ProcessTicketAsync(ProcessTicketDto dto, CancellationToken ct = default);
    Task<TicketDto> AddReplyAsync(Guid ticketId, string? content, string? note, string agentUserId, CancellationToken ct = default);
    Task<TicketDto> CloseTicketAsync(Guid ticketId, CancellationToken ct = default);
    Task<TicketDto> CancelTicketAsync(Guid ticketId, CancellationToken ct = default);
    Task<TicketDto> SetPendingAutoDispatchAsync(Guid ticketId, CancellationToken ct = default);

    Task<TicketDto> ManualDispatchAsync(Guid ticketId, string agentUserId, CancellationToken ct = default);
    Task AutoDispatchAsync(string appId, CancellationToken ct = default);
    Task<TicketDto?> SearchTicketByNumberAsync(string appId, string ticketNumber, CancellationToken ct = default);
}
