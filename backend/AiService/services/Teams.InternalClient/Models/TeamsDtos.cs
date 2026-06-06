namespace Teams.InternalClient.Models;

public class TeamMemberLookupRequestDto
{
    public Guid OwnerAccountId { get; set; }
    public List<string> Emails { get; set; } = new();
}

public class TeamMemberLookupDto
{
    public Guid MemberAccountId { get; set; }
    public string MemberEmail { get; set; } = string.Empty;
}
