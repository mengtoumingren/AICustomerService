using Teams.Host.Domain.Enums;

namespace Teams.Host.Application.Dtos;

public class TeamMemberDto
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public Guid MemberAccountId { get; set; }
    public string MemberEmail { get; set; } = string.Empty;
    public MemberStatus Status { get; set; }
    public JoinStatus JoinStatus { get; set; }
    public DateTime? JoinTime { get; set; }
}