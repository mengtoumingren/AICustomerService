using Applications.Host.Domain.Enums;

namespace Applications.Host.Application.Dtos;

public class CreateApplicationDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateApplicationDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class ApplicationDto
{
    public Guid Id { get; set; }
    public Guid OwnerAccountId { get; set; }
    public string OwnerAccount { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string AppId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public ApplicationStatus Status { get; set; }
    public bool IsAdmin { get; set; }
}

public class ApplicationSummaryDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ApplicationStatus Status { get; set; }
}

public class UpsertApplicationConfigDto
{
    public int SessionWindowHours { get; set; }
    public int? MaxMemberCount { get; set; }
}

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

public class UpdateAllowedFramingDomainsDto
{
    public List<string> Domains { get; set; } = new();
}

public class AllowedFramingDomainsDto
{
    public List<string> Domains { get; set; } = new();
    public DateTime LastUpdatedAt { get; set; }
}

public class AddApplicationMembersDto
{
    public List<string> MemberEmails { get; set; } = new();
}

public class RemoveApplicationMembersDto
{
    public List<Guid> MemberIds { get; set; } = new();
}

public class ChangeApplicationMemberStatusDto
{
    public bool Enable { get; set; }
}

public class ChangeMemberAdminStatusDto
{
    public bool IsAdmin { get; set; }
}

public class ApplicationMemberDto
{
    public Guid Id { get; set; }
    public Guid MemberAccountId { get; set; }
    public string MemberAccount { get; set; } = string.Empty;
    public string MemberEmail { get; set; } = string.Empty;
    public bool IsOwner { get; set; }
    public bool IsAdmin { get; set; }
    public ApplicationMemberStatus Status { get; set; }
    public ServiceStatus TicketServiceStatus { get; set; }
    public ServiceStatus CustomerServiceStatus { get; set; }
    public List<MemberTagDto> Tags { get; set; } = new();
    public DateTime UpdatedAt { get; set; }
}

public class MemberTagDto
{
    public Guid Id { get; set; }
    public string Dimension { get; set; } = string.Empty;
    public string TagValue { get; set; } = string.Empty;
}

public class UpdateMemberTagDto
{
    public string Dimension { get; set; } = string.Empty;
    public string TagValue { get; set; } = string.Empty;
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

public class UpsertClientLoginConfigDto
{
    public string ClientCode { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string AuthUrl { get; set; } = string.Empty;
    public string? ClientPageBaseUrl { get; set; }
}

public class ClientLoginConfigDto
{
    public Guid ApplicationId { get; set; }
    public string ClientCode { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string AuthUrl { get; set; } = string.Empty;
    public string ClientPageBaseUrl { get; set; } = string.Empty;
    public List<string> AllowedFramingDomains { get; set; } = new();
    public DateTime UpdatedAt { get; set; }
}

public class ClientLoginAuthRequestDto
{
    public string CredentialCode { get; set; } = string.Empty;
    public string AppId { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
}

public class ClientLoginAuthResultDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
}

public class ClientRefreshTokenRequestDto
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class PagedResultDto<T>
{
    public int TotalCount { get; set; }
    public IReadOnlyCollection<T> Items { get; set; } = Array.Empty<T>();
}

public class BatchOperationResultDto<T>
{
    public List<T> SuccessItems { get; set; } = new();
    public List<string> FailedKeys { get; set; } = new();
}

public class ClientAuthUserInfoDto
{
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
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