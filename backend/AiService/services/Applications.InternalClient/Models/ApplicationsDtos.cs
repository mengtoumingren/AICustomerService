namespace Applications.InternalClient.Models;

public class ApplicationConfigDto
{
    public Guid ApplicationId { get; set; }
    public string AppId { get; set; } = string.Empty;
    public int SessionWindowHours { get; set; }
    public int MaxMemberCount { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Client login credential code.</summary>
    public string? ClientCode { get; set; }
    /// <summary>Client login secret for HMAC signing.</summary>
    public string? ClientSecret { get; set; }
    /// <summary>Auth callback URL used by Applications.Host to verify client login.</summary>
    public string? AuthUrl { get; set; }
    /// <summary>Base URL of the client frontend page for redirect.</summary>
    public string? ClientPageBaseUrl { get; set; }
    /// <summary>Allowed framing domains for embedding in iframe.</summary>
    public List<string> AllowedFramingDomains { get; set; } = new();
}

public class ApplicationAccessDto
{
    public Guid ApplicationId { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public bool HasAccess { get; set; }
    public Guid OwnerAccountId { get; set; }
    public bool IsOwner { get; set; }
}

public enum PiiDetectionMethodClient
{
    Regex = 0,
    Keyword = 1,
    LLM = 2
}

public enum PiiProcessingMethodClient
{
    Detect = 0,
    Desensitize = 1
}

public class PiiDetectionRuleSummaryDto
{
    public Guid Id { get; set; }
    public string SensitiveType { get; set; } = string.Empty;
    public PiiDetectionMethodClient DetectionMethod { get; set; }
    public string DetectionContent { get; set; } = string.Empty;
    public PiiProcessingMethodClient ProcessingMethod { get; set; }
    public string? ReplacementText { get; set; }
}

public class PiiDetectRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class PiiDetectResponseDto
{
    public bool IsSensitive { get; set; }
    public string? ProcessedContent { get; set; }
    public List<string> MatchedTypes { get; set; } = new();
    public string? OriginalContent { get; set; }
}

public class ServiceEnabledMemberDto
{
    public Guid MemberAccountId { get; set; }
    public string MemberAccount { get; set; } = string.Empty;
    public string MemberEmail { get; set; } = string.Empty;
}

public class MemberTagQueryDto
{
    public string Dimension { get; set; } = string.Empty;
    public string TagValue { get; set; } = string.Empty;
}

public class BatchMemberInfoRequest
{
    public string AppId { get; set; } = string.Empty;
    public List<Guid> AccountIds { get; set; } = new();
}

public class AllowedFramingDomainsDto
{
    public List<string> Domains { get; set; } = new();
    public DateTime LastUpdatedAt { get; set; }
}
