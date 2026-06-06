using Applications.InternalClient.Models;

namespace Applications.InternalClient;

public interface IApplicationsInternalClient
{
    Task<ApplicationConfigDto?> GetConfigAsync(string appId, CancellationToken cancellationToken = default);
    Task<ApplicationAccessDto?> GetAccessAsync(string appId, Guid? requesterAccountId = null, CancellationToken cancellationToken = default);
    Task<List<PiiDetectionRuleSummaryDto>?> GetEnabledPiiRulesAsync(string appId, CancellationToken cancellationToken = default);
    Task<PiiDetectResponseDto?> DetectPiiAsync(PiiDetectRequestDto dto, CancellationToken cancellationToken = default);
    Task<List<ServiceEnabledMemberDto>?> GetTicketServiceEnabledMembersAsync(string appId, CancellationToken cancellationToken = default);
    Task<List<ServiceEnabledMemberDto>?> GetCustomerServiceEnabledMembersAsync(string appId, CancellationToken cancellationToken = default);
    Task<List<ServiceEnabledMemberDto>?> GetAdminMembersAsync(string appId, CancellationToken cancellationToken = default);
    Task<List<MemberTagQueryDto>?> GetMemberTagsAsync(string appId, string memberAccount, CancellationToken cancellationToken = default);
    Task<List<ServiceEnabledMemberDto>?> GetMembersBatchAsync(BatchMemberInfoRequest request, CancellationToken cancellationToken = default);
    Task<AllowedFramingDomainsDto?> GetAggregatedFramingDomainsAsync(CancellationToken cancellationToken = default);
}
