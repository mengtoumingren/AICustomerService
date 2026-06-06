namespace Teams.Host.Application.Dtos;

public class TeamDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid OwnerAccountId { get; set; }
    public bool IsOwner { get; set; }
}