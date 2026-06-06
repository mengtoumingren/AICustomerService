using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Applications.Host.Domain.Enums;

namespace Applications.Host.Domain.Entities;

public class PiiDetectionRule
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ApplicationId { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public AiApplication? Application { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string SensitiveType { get; private set; } = string.Empty;

    public PiiDetectionMethod DetectionMethod { get; private set; }

    [Required]
    public string DetectionContent { get; private set; } = string.Empty;

    public PiiProcessingMethod ProcessingMethod { get; private set; }

    [MaxLength(200)]
    public string? ReplacementText { get; private set; }

    public bool IsEnabled { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected PiiDetectionRule()
    {
    }

    public static PiiDetectionRule Create(
        Guid applicationId,
        string name,
        string sensitiveType,
        PiiDetectionMethod detectionMethod,
        string detectionContent,
        PiiProcessingMethod processingMethod,
        string? replacementText)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Rule name is required.");
        if (string.IsNullOrWhiteSpace(sensitiveType))
            throw new InvalidOperationException("Sensitive type is required.");
        if (string.IsNullOrWhiteSpace(detectionContent))
            throw new InvalidOperationException("Detection content is required.");

        return new PiiDetectionRule
        {
            ApplicationId = applicationId,
            Name = name.Trim(),
            SensitiveType = sensitiveType.Trim(),
            DetectionMethod = detectionMethod,
            DetectionContent = detectionContent.Trim(),
            ProcessingMethod = processingMethod,
            ReplacementText = replacementText?.Trim(),
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string name,
        string sensitiveType,
        PiiDetectionMethod detectionMethod,
        string detectionContent,
        PiiProcessingMethod processingMethod,
        string? replacementText)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Rule name is required.");
        if (string.IsNullOrWhiteSpace(sensitiveType))
            throw new InvalidOperationException("Sensitive type is required.");
        if (string.IsNullOrWhiteSpace(detectionContent))
            throw new InvalidOperationException("Detection content is required.");

        Name = name.Trim();
        SensitiveType = sensitiveType.Trim();
        DetectionMethod = detectionMethod;
        DetectionContent = detectionContent.Trim();
        ProcessingMethod = processingMethod;
        ReplacementText = replacementText?.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Enable()
    {
        IsEnabled = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Disable()
    {
        IsEnabled = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
