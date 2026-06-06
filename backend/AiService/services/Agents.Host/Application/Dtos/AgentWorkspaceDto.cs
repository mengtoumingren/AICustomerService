namespace Agents.Host.Application.Dtos;

public class AgentWorkspaceDto
{
    public Guid CurrentUserId { get; set; }
    public string CurrentAccount { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string? GatewayUrl { get; set; }
    public DateTime TimestampUtc { get; set; }
}