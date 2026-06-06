namespace Agents.Host.Application.Dtos;

public class GenerateSkillRequestDto
{
    public string Description { get; set; } = string.Empty;
}

public class GenerateSkillResponseDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int AvailableScopes { get; set; }
}
