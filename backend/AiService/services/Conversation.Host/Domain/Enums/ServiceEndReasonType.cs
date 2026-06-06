namespace Conversation.Host.Domain.Enums;

public enum ServiceEndReasonType
{
    CustomerInitiative = 0,
    AgentCompleted = 1,
    AgentTimeoutNoResponse = 2,
    CustomerOffline = 3,
}
