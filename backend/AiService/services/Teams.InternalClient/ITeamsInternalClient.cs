using Teams.InternalClient.Models;

namespace Teams.InternalClient;

public interface ITeamsInternalClient
{
    Task<List<TeamMemberLookupDto>?> GetJoinedMembersByEmailsAsync(TeamMemberLookupRequestDto dto, CancellationToken cancellationToken = default);
}
