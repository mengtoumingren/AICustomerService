using Auditlog.Host.Application;
using Auditlog.Host.Application.Dtos;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.EventBus.Abstractions;

namespace Auditlog.Host.EventHandlers;

public class AuditLogCreatedIntegrationEventHandler
    : IIntegrationEventHandler<AuditLogCreatedIntegrationEvent>
{
    private readonly IAuditlogService _auditlogService;

    public AuditLogCreatedIntegrationEventHandler(IAuditlogService auditlogService)
    {
        _auditlogService = auditlogService;
    }

    public async Task Handle(AuditLogCreatedIntegrationEvent @event)
    {
        var dto = new CreateAuditLogDto
        {
            ServiceName = @event.ServiceName,
            ActionType = @event.ActionType,
            ResourceType = @event.ResourceType,
            ResourceId = @event.ResourceId,
            Description = @event.Description,
            AccountId = @event.AccountId,
            TargetUserId = @event.TargetUserId,
            CustomerId = @event.CustomerId,
            OperatorName = @event.OperatorName,
            OperatorSource = @event.OperatorSource,
            Detail = @event.Detail,
            ClientIp = @event.ClientIp,
            UserAgent = @event.UserAgent,
            Result = @event.Result,
            Remarks = @event.Remarks,
            CorrelationId = @event.CorrelationId,
            TenantId = @event.TenantId,
            AppId = @event.AppId,
            ActionTime = @event.ActionTime,
            DurationMs = @event.DurationMs,
        };

        await _auditlogService.CreateAsync(dto);
    }
}
