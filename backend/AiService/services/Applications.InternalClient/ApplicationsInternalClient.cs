using Applications.InternalClient.Models;
using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Applications.InternalClient;

public class ApplicationsInternalClient : ServiceClientBase, IApplicationsInternalClient
{
    public const string OptionsName = "RemoteServices:ApplicationsService";

    public ApplicationsInternalClient(
        HttpClient httpClient,
        IOptionsMonitor<RemoteServiceOptions> options,
        ILogger<ApplicationsInternalClient> logger)
        : base(httpClient, options.Get(OptionsName), logger)
    {
    }

    public Task<ApplicationConfigDto?> GetConfigAsync(string appId, CancellationToken cancellationToken = default)
    {
        return GetAsync<ApplicationConfigDto>("api/internal/InternalApplications/config", new() { ["appId"] = appId });
    }

    public Task<ApplicationAccessDto?> GetAccessAsync(string appId, Guid? requesterAccountId = null, CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string> { ["appId"] = appId };
        if (requesterAccountId.HasValue)
            query["requesterAccountId"] = requesterAccountId.Value.ToString();
        return GetAsync<ApplicationAccessDto>("api/internal/InternalApplications/access", query);
    }

    public Task<List<PiiDetectionRuleSummaryDto>?> GetEnabledPiiRulesAsync(string appId, CancellationToken cancellationToken = default)
    {
        return GetAsync<List<PiiDetectionRuleSummaryDto>>("api/internal/InternalApplications/pii-rules", new() { ["appId"] = appId });
    }

    public Task<PiiDetectResponseDto?> DetectPiiAsync(PiiDetectRequestDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<PiiDetectRequestDto, PiiDetectResponseDto>("api/internal/InternalApplications/pii-detect", dto);
    }

    public Task<List<ServiceEnabledMemberDto>?> GetTicketServiceEnabledMembersAsync(string appId, CancellationToken cancellationToken = default)
    {
        return GetAsync<List<ServiceEnabledMemberDto>>("api/internal/InternalMembers/ticket-service-enabled", new() { ["appId"] = appId });
    }

    public Task<List<ServiceEnabledMemberDto>?> GetCustomerServiceEnabledMembersAsync(string appId, CancellationToken cancellationToken = default)
    {
        return GetAsync<List<ServiceEnabledMemberDto>>("api/internal/InternalMembers/customer-service-enabled", new() { ["appId"] = appId });
    }

    public Task<List<ServiceEnabledMemberDto>?> GetAdminMembersAsync(string appId, CancellationToken cancellationToken = default)
    {
        return GetAsync<List<ServiceEnabledMemberDto>>("api/internal/InternalMembers/admins", new() { ["appId"] = appId });
    }

    public Task<List<MemberTagQueryDto>?> GetMemberTagsAsync(string appId, string memberAccount, CancellationToken cancellationToken = default)
    {
        return GetAsync<List<MemberTagQueryDto>>("api/internal/InternalMembers/tags", new() { ["appId"] = appId, ["memberAccount"] = memberAccount });
    }

    public Task<List<ServiceEnabledMemberDto>?> GetMembersBatchAsync(BatchMemberInfoRequest request, CancellationToken cancellationToken = default)
    {
        return PostAsync<BatchMemberInfoRequest, List<ServiceEnabledMemberDto>>("api/internal/InternalMembers/batch-info", request);
    }

    public Task<AllowedFramingDomainsDto?> GetAggregatedFramingDomainsAsync(CancellationToken cancellationToken = default)
    {
        return GetAsync<AllowedFramingDomainsDto>("api/internal/InternalApplications/aggregated-framing-domains");
    }
}
