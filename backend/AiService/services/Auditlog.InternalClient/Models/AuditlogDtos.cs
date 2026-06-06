namespace Auditlog.InternalClient.Models;

public class CreateAuditLogDto
{
    public string ServiceName { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string? ResourceType { get; set; }
    public string? ResourceId { get; set; }
    public string? Description { get; set; }
    public Guid? AccountId { get; set; }
    public string? CustomerId { get; set; }
    public Guid? TargetUserId { get; set; }
    public string? OperatorName { get; set; }
    public string? OperatorSource { get; set; }
    public string? Detail { get; set; }
    public string? ClientIp { get; set; }
    public string? UserAgent { get; set; }
    public string Result { get; set; } = "Success";
    public string? Remarks { get; set; }
    public string? CorrelationId { get; set; }
    public Guid? TenantId { get; set; }
    public string? AppId { get; set; }
    public DateTime? ActionTime { get; set; }
    public long? DurationMs { get; set; }
    public Guid? OperatorId { get; set; }
}

public class AuditLogEntryDto
{
    public Guid Id { get; set; }
    public Guid? AccountId { get; set; }
    public string? CustomerId { get; set; }
    public string? OperatorName { get; set; }
    public string? OperatorSource { get; set; }
    public Guid? TargetUserId { get; set; }
    public string? ResourceType { get; set; }
    public string? ResourceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string Result { get; set; } = "Success";
    public DateTime ActionTime { get; set; }
    public string? Description { get; set; }
    public string? Remarks { get; set; }
    public string? Detail { get; set; }
    public string? ClientIp { get; set; }
    public string? UserAgent { get; set; }
    public string? CorrelationId { get; set; }
    public Guid? TenantId { get; set; }
    public string? AppId { get; set; }
    public long? DurationMs { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? OperatorId { get; set; }
}
