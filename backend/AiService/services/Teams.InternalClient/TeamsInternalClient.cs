using Teams.InternalClient.Models;
using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Teams.InternalClient;

public class TeamsInternalClient : ServiceClientBase, ITeamsInternalClient
{
    public const string OptionsName = "RemoteServices:TeamsService";

    public TeamsInternalClient(
        HttpClient httpClient,
        IOptionsMonitor<RemoteServiceOptions> options,
        ILogger<TeamsInternalClient> logger)
        : base(httpClient, options.Get(OptionsName), logger)
    {
    }

    public Task<List<TeamMemberLookupDto>?> GetJoinedMembersByEmailsAsync(TeamMemberLookupRequestDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<TeamMemberLookupRequestDto, List<TeamMemberLookupDto>>("api/internal/InternalTeams/members/by-emails", dto);
    }
}
