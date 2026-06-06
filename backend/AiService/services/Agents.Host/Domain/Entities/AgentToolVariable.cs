using System.ComponentModel.DataAnnotations;

namespace Agents.Host.Domain.Entities;

public class AgentToolVariable
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; private set; } = string.Empty;

    [Required]
    public string Value { get; private set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; private set; } = string.Empty;

    public bool IsConfidential { get; private set; }

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected AgentToolVariable()
    {
    }

    public static AgentToolVariable Create(string appId, string name, string value, string? description, bool isConfidential = false)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Tool variable name is required.");
        }

        return new AgentToolVariable
        {
            AppId = appId.Trim(),
            Name = name.Trim(),
            Value = value?.Trim() ?? string.Empty,
            Description = description?.Trim() ?? string.Empty,
            IsConfidential = isConfidential,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(string name, string value, string? description, bool? isConfidential = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Tool variable name is required.");
        }

        Name = name.Trim();
        Value = value?.Trim() ?? string.Empty;
        Description = description?.Trim() ?? string.Empty;
        if (isConfidential.HasValue)
        {
            IsConfidential = isConfidential.Value;
        }
        UpdatedAtUtc = DateTime.UtcNow;
    }
}