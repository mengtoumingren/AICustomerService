namespace Agents.InternalClient.Models;

public class AgentInitializationStatusDto
{
    public string ServiceName { get; set; } = string.Empty;
    public bool HasDatabaseConfigured { get; set; }
    public bool HasJwtConfigured { get; set; }
    public bool HasServiceAuthConfigured { get; set; }
    public bool HasGatewayConfigured { get; set; }
    public bool HasEventBusConfigured { get; set; }
    public DateTime TimestampUtc { get; set; }
}
