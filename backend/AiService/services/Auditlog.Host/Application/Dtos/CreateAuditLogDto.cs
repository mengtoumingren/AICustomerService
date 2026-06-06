namespace Auditlog.Host.Application.Dtos;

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

public class AuditLogQueryDto
{
    public string? ServiceName { get; set; }
    public string? ActionType { get; set; }
    public string? ResourceType { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? TargetUserId { get; set; }
    public string? Result { get; set; }
    public string? AppId { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    /// <summary>When true, restricts results to the current user's own actions and actions in their owned applications.</summary>
    public bool SelfScope { get; set; }
    /// <summary>Application IDs the current user owns. Used with SelfScope to include app-scoped logs.</summary>
    public List<string>? OwnedAppIds { get; set; }
}

public class PagedResultDto<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
