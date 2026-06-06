using System.ComponentModel.DataAnnotations;
using Applications.Host.Domain.Enums;

namespace Applications.Host.Domain.Entities;

public class AiApplication
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid OwnerAccountId { get; set; }

    [Required]
    [MaxLength(100)]
    public string OwnerAccount { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; private set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public ApplicationStatus Status { get; private set; } = ApplicationStatus.Enabled;

    public ApplicationConfiguration? Configuration { get; set; }

    public ClientLoginConfiguration? ClientLoginConfiguration { get; set; }

    public ICollection<ApplicationMember> Members { get; set; } = new List<ApplicationMember>();

    public ICollection<CustomerLoginRecord> LoginRecords { get; set; } = new List<CustomerLoginRecord>();

    public ICollection<PiiDetectionRule> PiiDetectionRules { get; set; } = new List<PiiDetectionRule>();

    protected AiApplication()
    {
    }

    public static AiApplication Create(Guid ownerAccountId, string ownerAccount, string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Application name is required.");
        }

        return new AiApplication
        {
            OwnerAccountId = ownerAccountId,
            OwnerAccount = ownerAccount,
            Name = name.Trim(),
            Description = description?.Trim() ?? string.Empty,
            AppId = $"app_{Guid.NewGuid():N}",
            CreatedAt = DateTime.UtcNow,
            Status = ApplicationStatus.Enabled
        };
    }

    public void UpdateInfo(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Application name is required.");
        }

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
    }

    public void Enable()
    {
        Status = ApplicationStatus.Enabled;
    }

    public void Disable()
    {
        Status = ApplicationStatus.Disabled;
    }
}