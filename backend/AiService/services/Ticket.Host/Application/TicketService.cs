using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ticket.Host.Application.Dispatch;
using Ticket.Host.Application.Dtos;
using Ticket.Host.Domain.Entities;
using Ticket.Host.Domain.Enums;
using Ticket.Host.Events;
using Ticket.Host.Infrastructure.Data;
using Frameworks.EventBus.Abstractions;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.AuditLog.Abstractions.Constants;
using Frameworks.Authentication;
using TicketEntity = Ticket.Host.Domain.Entities.Ticket;
using Applications.InternalClient;
using Applications.InternalClient.Models;

namespace Ticket.Host.Application;

public class TicketService : ITicketService
{
    private readonly TicketDbContext _context;
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly ITicketDispatchStrategy _dispatchStrategy;
    private readonly ILogger<TicketService> _logger;
    private readonly ICurrentUser _currentUser;
    private readonly IEventBus? _eventBus;

    public TicketService(
        TicketDbContext context,
        IApplicationsInternalClient applicationsClient,
        ITicketDispatchStrategy dispatchStrategy,
        ILogger<TicketService> logger,
        ICurrentUser currentUser,
        IServiceProvider serviceProvider)
    {
        _context = context;
        _applicationsClient = applicationsClient;
        _dispatchStrategy = dispatchStrategy;
        _logger = logger;
        _currentUser = currentUser;
        _eventBus = serviceProvider.GetService<IEventBus>();
    }

    public async Task<TicketDto> CreateTicketAsync(CreateTicketDto dto, CancellationToken ct = default)
    {
        var ticket = TicketEntity.Create(
            dto.AppId, dto.CustomerId ?? "unknown", dto.Title, dto.Content,
            dto.ContentType, dto.ConversationSessionId, dto.Priority);
        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync(ct);

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new TicketCreatedIntegrationEvent(dto.AppId, ticket.Id));

            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "ticket-service",
                ActionType = AuditActionTypes.TicketCreated,
                ResourceType = "Ticket",
                ResourceId = ticket.Id.ToString(),
                AppId = dto.AppId,
                CustomerId = dto.CustomerId,
                AccountId = _currentUser.UserSource == AiUserSources.Platform ? _currentUser.Id : null,
                OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : dto.CustomerId ?? "unknown",
                OperatorSource = _currentUser.UserSource,
                Description = $"创建工单: {dto.Title}",
                Result = "Success",
            });
        }

        return MapTicket(ticket);
    }

    public async Task<TicketDto?> GetTicketAsync(Guid ticketId, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .Include(x => x.Replies)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == ticketId, ct);
        return ticket == null ? null : MapTicket(ticket);
    }

    public async Task<TicketDto?> GetTicketByNumberAsync(string ticketNumber, string? customerId = null, CancellationToken ct = default)
    {
        var query = _context.Tickets
            .Include(x => x.Replies)
            .AsNoTracking()
            .Where(x => x.TicketNumber == ticketNumber);

        if (!string.IsNullOrWhiteSpace(customerId))
            query = query.Where(x => x.CustomerId == customerId);

        var ticket = await query.FirstOrDefaultAsync(ct);
        return ticket == null ? null : MapTicket(ticket);
    }

    public async Task<TicketDto?> SearchTicketByNumberAsync(string appId, string ticketNumber, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .Include(x => x.Replies)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppId == appId && x.TicketNumber == ticketNumber, ct);
        if (ticket == null) return null;
        var dto = MapTicket(ticket);
        await PopulateAgentNameAsync(appId, dto, ct);
        return dto;
    }

    public async Task<PagedResultDto<TicketListItemDto>> ListTicketsAsync(
        string appId, TicketStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);

        var query = _context.Tickets
            .AsNoTracking()
            .Where(x => x.AppId == appId);

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new TicketListItemDto
            {
                Id = x.Id,
                TicketNumber = x.TicketNumber,
                AppId = x.AppId,
                Title = x.Title,
                Status = x.Status.ToString(),
                Priority = x.Priority.ToString(),
                AssignedAgentUserId = x.AssignedAgentUserId,
                CreatedAtUtc = x.CreatedAtUtc,
                ReplyCount = x.Replies.Count,
            })
            .ToListAsync(ct);

        await PopulateAgentNamesAsync(appId, items, ct);
        return new PagedResultDto<TicketListItemDto> { TotalCount = totalCount, Items = items };
    }

    public async Task<PagedResultDto<TicketListItemDto>> ListAgentTicketsAsync(
        string appId, string agentUserId, TicketStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);

        var query = _context.Tickets
            .AsNoTracking()
            .Where(x => x.AppId == appId && x.AssignedAgentUserId == agentUserId);

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new TicketListItemDto
            {
                Id = x.Id,
                TicketNumber = x.TicketNumber,
                AppId = x.AppId,
                Title = x.Title,
                Status = x.Status.ToString(),
                Priority = x.Priority.ToString(),
                AssignedAgentUserId = x.AssignedAgentUserId,
                CreatedAtUtc = x.CreatedAtUtc,
                ReplyCount = x.Replies.Count,
            })
            .ToListAsync(ct);

        return new PagedResultDto<TicketListItemDto> { TotalCount = totalCount, Items = items };
    }

    public async Task<PagedResultDto<TicketListItemDto>> ListPendingDispatchTicketsAsync(
        string appId, int page, int pageSize, CancellationToken ct = default)
    {
        return await ListTicketsAsync(appId, TicketStatus.PendingAutoDispatch, page, pageSize, ct);
    }

    public async Task<TicketDto> AcceptTicketAsync(Guid ticketId, string agentUserId, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.Id == ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        if (ticket.AssignedAgentUserId != agentUserId)
            throw new InvalidOperationException("This ticket is not assigned to you.");

        ticket.StartProcess();
        await _context.SaveChangesAsync(ct);
        return MapTicket(ticket);
    }

    public async Task<TicketDto> ProcessTicketAsync(ProcessTicketDto dto, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(x => x.Id == dto.TicketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        if (ticket.Status != TicketStatus.Processing)
            throw new InvalidOperationException("Ticket must be in Processing status to process.");

        ticket.AddReply(dto.ReplyContent, dto.AgentUserId?.ToString() ?? "", dto.Note);
        ticket.CompleteProcess();

        await _context.SaveChangesAsync(ct);

        if (_eventBus != null)
        {
            if (!string.IsNullOrWhiteSpace(dto.ReplyContent))
            {
                await _eventBus.PublishAsync(new TicketProcessedIntegrationEvent(
                    ticket.AppId, ticket.Id, ticket.ConversationSessionId, ticket.CustomerId,
                    dto.ReplyContent, dto.AgentUserId ?? "system"));
            }

            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "ticket-service",
                ActionType = AuditActionTypes.TicketProcessed,
                ResourceType = "Ticket",
                ResourceId = ticket.Id.ToString(),
                AppId = ticket.AppId,
                CustomerId = ticket.CustomerId,
                AccountId = _currentUser.UserSource == AiUserSources.Platform ? _currentUser.Id : null,
                OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : dto.AgentUserId ?? "system",
                OperatorSource = _currentUser.UserSource,
                Description = $"处理工单: {ticket.Title}",
                Result = "Success",
            });
        }

        return MapTicket(ticket);
    }

    public async Task<TicketDto> AddReplyAsync(Guid ticketId, string? content, string? note, string agentUserId, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.Id == ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        if (ticket.Status is TicketStatus.Closed or TicketStatus.Cancelled)
            throw new InvalidOperationException("Cannot add reply to a closed or cancelled ticket.");

        ticket.AddReply(content, agentUserId, note);
        await _context.SaveChangesAsync(ct);

        return MapTicket(ticket);
    }

    public async Task<TicketDto> CloseTicketAsync(Guid ticketId, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.Id == ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        ticket.Close();
        await _context.SaveChangesAsync(ct);

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "ticket-service",
                ActionType = AuditActionTypes.TicketClosed,
                ResourceType = "Ticket",
                ResourceId = ticket.Id.ToString(),
                AppId = ticket.AppId,
                CustomerId = ticket.CustomerId,
                AccountId = _currentUser.UserSource == AiUserSources.Platform ? _currentUser.Id : null,
                OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : ticket.AssignedAgentUserId ?? "system",
                OperatorSource = _currentUser.UserSource,
                Description = $"关闭工单: {ticket.Title}",
                Result = "Success",
            });
        }

        return MapTicket(ticket);
    }

    public async Task<TicketDto> CancelTicketAsync(Guid ticketId, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.Id == ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        ticket.Cancel();
        await _context.SaveChangesAsync(ct);

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "ticket-service",
                ActionType = AuditActionTypes.TicketCancelled,
                ResourceType = "Ticket",
                ResourceId = ticket.Id.ToString(),
                AppId = ticket.AppId,
                CustomerId = ticket.CustomerId,
                AccountId = _currentUser.UserSource == AiUserSources.Platform ? _currentUser.Id : null,
                OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : ticket.AssignedAgentUserId ?? "system",
                OperatorSource = _currentUser.UserSource,
                Description = $"取消工单: {ticket.Title}",
                Result = "Success",
            });
        }

        return MapTicket(ticket);
    }

    public async Task<TicketDto> SetPendingAutoDispatchAsync(Guid ticketId, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.Id == ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        ticket.SetPendingAutoDispatch();
        await _context.SaveChangesAsync(ct);
        return MapTicket(ticket);
    }

    public async Task<TicketDto> ManualDispatchAsync(Guid ticketId, string agentUserId, CancellationToken ct = default)
    {
        var ticket = await _context.Tickets
            .Include(x => x.Replies)
            .FirstOrDefaultAsync(x => x.Id == ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        ticket.AssignToAgent(agentUserId);
        await _context.SaveChangesAsync(ct);
        return MapTicket(ticket);
    }

    public async Task AutoDispatchAsync(string appId, CancellationToken ct = default)
    {
        var pendingTickets = await _context.Tickets
            .Where(x => x.AppId == appId && x.Status == TicketStatus.PendingAutoDispatch)
            .OrderBy(x => x.CreatedAtUtc)
            .ToListAsync(ct);

        var enabledMembers = await _applicationsClient.GetTicketServiceEnabledMembersAsync(appId) ?? new List<ServiceEnabledMemberDto>();

        foreach (var ticket in pendingTickets)
        {
            try
            {
                if (ticket.DispatchAttemptCount >= 3)
                {
                    ticket.SetPendingManualDispatch();
                    if (_eventBus != null)
                    {
                        await _eventBus.PublishAsync(
                            new TicketAutoDispatchFailedIntegrationEvent(appId, ticket.Id, ticket.DispatchAttemptCount));
                    }
                    await _context.SaveChangesAsync(ct);
                    continue;
                }

                var availableAgentId = await _dispatchStrategy.SelectAgentAsync(
                    appId, ticket.Title, ticket.Content, enabledMembers, ct);

                if (availableAgentId.HasValue)
                {
                    ticket.AssignToAgent(availableAgentId.Value.ToString());
                }
                else
                {
                    ticket.IncrementDispatchAttempt();
                    if (ticket.DispatchAttemptCount >= 3)
                    {
                        ticket.SetPendingManualDispatch();
                        if (_eventBus != null)
                        {
                            await _eventBus.PublishAsync(
                                new TicketAutoDispatchFailedIntegrationEvent(appId, ticket.Id, ticket.DispatchAttemptCount));
                        }
                    }
                }

                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning(
                    "Concurrency conflict dispatching ticket {TicketId}, will retry on next cycle",
                    ticket.Id);
                _context.Entry(ticket).State = EntityState.Detached;
            }
        }
    }

    private async Task PopulateAgentNameAsync(string appId, TicketDto dto, CancellationToken ct)
    {
        if (dto.AssignedAgentUserId == null) return;
        var members = await _applicationsClient.GetMembersBatchAsync(new BatchMemberInfoRequest { AppId = appId, AccountIds = new() { Guid.Parse(dto.AssignedAgentUserId) } }) ?? new();
        dto.AssignedAgentName = members.FirstOrDefault()?.MemberEmail;
    }

    private async Task PopulateAgentNamesAsync(string appId, List<TicketListItemDto> items, CancellationToken ct)
    {
        var agentIds = items
            .Where(x => x.AssignedAgentUserId != null)
            .Select(x => Guid.TryParse(x.AssignedAgentUserId, out var id) ? id : (Guid?)null)
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();

        if (agentIds.Count == 0) return;

        var members = await _applicationsClient.GetMembersBatchAsync(new BatchMemberInfoRequest { AppId = appId, AccountIds = agentIds }) ?? new();
        var lookup = members.ToDictionary(m => m.MemberAccountId.ToString(), m => m.MemberEmail);

        foreach (var item in items)
        {
            if (item.AssignedAgentUserId != null && lookup.TryGetValue(item.AssignedAgentUserId, out var name))
            {
                item.AssignedAgentName = name;
            }
        }
    }

    private static TicketDto MapTicket(TicketEntity ticket)
    {
        return new TicketDto
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            AppId = ticket.AppId,
            Title = ticket.Title,
            Content = ticket.Content,
            ContentType = ticket.ContentType.ToString(),
            Status = ticket.Status.ToString(),
            Priority = ticket.Priority.ToString(),
            AssignedAgentUserId = ticket.AssignedAgentUserId,
            CustomerId = ticket.CustomerId,
            CreatedAtUtc = ticket.CreatedAtUtc,
            Replies = ticket.Replies.OrderBy(r => r.CreatedAtUtc).Select(r => new TicketReplyDto
            {
                Id = r.Id,
                Content = r.Content,
                Note = r.Note,
                AgentUserId = r.AgentUserId,
                IsFromSystem = r.IsFromSystem,
                CreatedAtUtc = r.CreatedAtUtc,
            }).ToList(),
        };
    }
}
