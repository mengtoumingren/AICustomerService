using Frameworks.EventBus.Events;

namespace Frameworks.AuditLog.Abstractions.Events;

public record AuditLogCreatedIntegrationEvent : IntegrationEvent
{
    public string ServiceName { get; init; } = string.Empty;
    public string ActionType { get; init; } = string.Empty;
    public string? ResourceType { get; init; }
    public string? ResourceId { get; init; }
    public string? Description { get; init; }
    public Guid? AccountId { get; init; }
    public string? CustomerId { get; init; }
    public Guid? TargetUserId { get; init; }
    public string? OperatorName { get; init; }
    public string? OperatorSource { get; init; }
    public string? Detail { get; init; }
    public string? ClientIp { get; init; }
    public string? UserAgent { get; init; }
    public string Result { get; init; } = "Success";
    public string? Remarks { get; init; }
    public string? CorrelationId { get; init; }
    public Guid? TenantId { get; init; }
    public string? AppId { get; init; }
    public DateTime? ActionTime { get; init; }
    public long? DurationMs { get; init; }
}
