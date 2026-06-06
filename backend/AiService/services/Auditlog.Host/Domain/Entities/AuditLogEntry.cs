using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Auditlog.Host.Domain.Entities;

[Table("AuditLogEntries")]
public class AuditLogEntry
{
    [Key]
    public Guid Id { get; set; }

    // 操作主体（谁做的）
    public Guid? AccountId { get; set; }

    /// <summary>应用客户标识（客户端请求的来源客户）</summary>
    [MaxLength(200)]
    public string? CustomerId { get; set; }

    [MaxLength(200)]
    public string? OperatorName { get; set; }

    [MaxLength(20)]
    public string? OperatorSource { get; set; }

    // 操作客体（对谁/什么做的）
    public Guid? TargetUserId { get; set; }

    [MaxLength(100)]
    public string? ResourceType { get; set; }

    [MaxLength(100)]
    public string? ResourceId { get; set; }

    // 操作定义
    [Required, MaxLength(50)]
    public string ServiceName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string ActionType { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Result { get; set; } = "Success";

    // 时间
    public DateTime ActionTime { get; set; } = DateTime.UtcNow;

    // 描述与详情
    [MaxLength(500)]
    public string? Description { get; set; }

    public string? Remarks { get; set; }

    public string? Detail { get; set; }

    // 请求上下文
    [MaxLength(50)]
    public string? ClientIp { get; set; }

    [MaxLength(500)]
    public string? UserAgent { get; set; }

    // 分布式追踪
    [MaxLength(100)]
    public string? CorrelationId { get; set; }

    // 租户/组织隔离
    public Guid? TenantId { get; set; }

    // 应用 ID（关联的所属应用）
    [MaxLength(100)]
    public string? AppId { get; set; }

    // 性能
    public long? DurationMs { get; set; }

    // 审计元数据
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // 保留字段（向后兼容）
    public Guid? OperatorId { get; set; }
}
