namespace Teams.Host.Application.Dtos;

public class TeamContextDto
{
    public TeamDto? OwnedTeam { get; set; }
    public TeamDto? JoinedTeam { get; set; }
}