using Applications.Host.Application.Dtos;

namespace Applications.Host.Application;

public interface IApplicationService
{
    Task<ApplicationDto> CreateApplicationAsync(Guid currentUserId, string currentAccount, CreateApplicationDto dto);
    Task<ApplicationDto?> UpdateApplicationAsync(Guid ownerAccountId, Guid applicationId, UpdateApplicationDto dto);
    Task<ApplicationDto?> GetApplicationAsync(Guid requesterAccountId, Guid applicationId);
    Task<ApplicationConfigDto?> GetApplicationConfigAsync(Guid requesterAccountId, Guid applicationId);
    Task<ApplicationConfigDto?> GetApplicationConfigByAppIdAsync(string appId);
    Task<ApplicationConfigDto> UpsertApplicationConfigAsync(Guid ownerAccountId, Guid applicationId, UpsertApplicationConfigDto dto);
    Task<bool> ChangeApplicationStatusAsync(Guid ownerAccountId, Guid applicationId, bool enable);
    Task<PagedResultDto<ApplicationMemberDto>> GetApplicationMembersAsync(Guid requesterAccountId, Guid applicationId, int page, int pageSize);
    Task<BatchOperationResultDto<ApplicationMemberDto>> AddApplicationMembersAsync(Guid ownerAccountId, Guid applicationId, AddApplicationMembersDto dto);
    Task<BatchOperationResultDto<Guid>> RemoveApplicationMembersAsync(Guid ownerAccountId, Guid applicationId, RemoveApplicationMembersDto dto);
    Task<bool> ChangeApplicationMemberStatusAsync(Guid ownerAccountId, Guid applicationId, Guid memberId, bool enable);
    Task<bool> ChangeMemberAdminStatusAsync(Guid ownerAccountId, Guid applicationId, Guid memberId, bool isAdmin);
    Task<IReadOnlyCollection<ApplicationSummaryDto>> GetCreatedApplicationsAsync(Guid ownerAccountId);
    Task<IReadOnlyCollection<ApplicationSummaryDto>> GetJoinedApplicationsAsync(Guid memberAccountId);
    Task<ClientLoginConfigDto?> GetClientLoginConfigAsync(Guid ownerAccountId, Guid applicationId);
    Task<ClientLoginConfigDto> UpsertClientLoginConfigAsync(Guid ownerAccountId, Guid applicationId, UpsertClientLoginConfigDto dto);
    Task<ClientLoginAuthResultDto> AuthenticateClientAsync(ClientLoginAuthRequestDto dto);
    Task<ClientLoginAuthResultDto> RefreshClientTokenAsync(ClientRefreshTokenRequestDto dto);
    Task<ApplicationAccessDto?> GetApplicationAccessAsync(string appId, Guid? requesterAccountId);
    Task DisableMembersByAccountIdAsync(Guid memberAccountId);

    // Service status
    Task<bool> UpdateTicketServiceStatusAsync(Guid applicationId, Guid memberId, bool enable, Guid requesterAccountId);
    Task<bool> UpdateCustomerServiceStatusAsync(Guid applicationId, Guid memberId, bool enable, Guid requesterAccountId);

    // Member tags
    Task<PagedResultDto<MemberTagDto>> GetMemberTagsAsync(Guid applicationId, Guid memberId, int page, int pageSize);
    Task<MemberTagDto> AddOrUpdateMemberTagAsync(Guid applicationId, Guid memberId, UpdateMemberTagDto dto, Guid requesterAccountId);
    Task<bool> RemoveMemberTagAsync(Guid applicationId, Guid memberId, Guid tagId, Guid requesterAccountId);

    // Internal
    Task<List<ServiceEnabledMemberDto>> GetTicketServiceEnabledMembersAsync(string appId);
    Task<List<ServiceEnabledMemberDto>> GetCustomerServiceEnabledMembersAsync(string appId);
    Task<List<ServiceEnabledMemberDto>> GetAdminMembersAsync(string appId);
    Task<List<ServiceEnabledMemberDto>> GetMembersByAccountIdsAsync(BatchMemberInfoRequest request);
    Task<List<MemberTagQueryDto>> GetMemberTagsByAccountAsync(string appId, string memberAccount);

    // Framing domains
    Task<ClientLoginConfigDto> UpdateAllowedFramingDomainsAsync(Guid ownerAccountId, Guid applicationId, UpdateAllowedFramingDomainsDto dto);
    Task<AllowedFramingDomainsDto> GetAggregatedFramingDomainsAsync();
}