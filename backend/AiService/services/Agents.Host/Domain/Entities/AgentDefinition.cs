using System.ComponentModel.DataAnnotations;

namespace Agents.Host.Domain.Entities;

public class AgentDefinition
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string AppId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public Guid OwnerAccountId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}