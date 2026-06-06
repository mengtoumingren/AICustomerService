namespace Teams.Host.Application.Dtos;

public class CreateOrUpdateTeamDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}