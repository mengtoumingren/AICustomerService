namespace Agents.InternalClient.Models;

public class AgentAvailableToolDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string PackageFileName { get; set; } = string.Empty;
    public string EntryDllName { get; set; } = string.Empty;
}
