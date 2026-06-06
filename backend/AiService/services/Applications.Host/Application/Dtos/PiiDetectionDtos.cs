using Applications.Host.Domain.Enums;

namespace Applications.Host.Application.Dtos;

public class PiiDetectionRuleDto
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SensitiveType { get; set; } = string.Empty;
    public PiiDetectionMethod DetectionMethod { get; set; }
    public string DetectionContent { get; set; } = string.Empty;
    public PiiProcessingMethod ProcessingMethod { get; set; }
    public string? ReplacementText { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class CreatePiiDetectionRuleDto
{
    public string Name { get; set; } = string.Empty;
    public string SensitiveType { get; set; } = string.Empty;
    public PiiDetectionMethod DetectionMethod { get; set; }
    public string DetectionContent { get; set; } = string.Empty;
    public PiiProcessingMethod ProcessingMethod { get; set; }
    public string? ReplacementText { get; set; }
}

public class UpdatePiiDetectionRuleDto
{
    public string Name { get; set; } = string.Empty;
    public string SensitiveType { get; set; } = string.Empty;
    public PiiDetectionMethod DetectionMethod { get; set; }
    public string DetectionContent { get; set; } = string.Empty;
    public PiiProcessingMethod ProcessingMethod { get; set; }
    public string? ReplacementText { get; set; }
}

public class PiiDetectionRuleSummaryDto
{
    public Guid Id { get; set; }
    public string SensitiveType { get; set; } = string.Empty;
    public PiiDetectionMethod DetectionMethod { get; set; }
    public string DetectionContent { get; set; } = string.Empty;
    public PiiProcessingMethod ProcessingMethod { get; set; }
    public string? ReplacementText { get; set; }
}
