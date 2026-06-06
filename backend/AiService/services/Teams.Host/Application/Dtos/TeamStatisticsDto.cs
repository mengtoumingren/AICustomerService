namespace Teams.Host.Application.Dtos;

public class TeamSummaryStatsDto
{
    public int TotalMembers { get; set; }
    public int PendingInvitations { get; set; }
    public int PendingApplications { get; set; }
    public bool IsTeamOwner { get; set; }
}

public class TeamMemberOverviewDto
{
    public Guid Id { get; set; }
    public Guid MemberAccountId { get; set; }
    public string MemberEmail { get; set; } = string.Empty;
    public int Status { get; set; }
    public int JoinStatus { get; set; }
    public bool IsOwner { get; set; }
}
