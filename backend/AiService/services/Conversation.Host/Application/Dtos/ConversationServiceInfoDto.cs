namespace Conversation.Host.Application.Dtos;

public class ConversationServiceInfoDto
{
    public string ServiceName { get; set; } = string.Empty;

    public bool EventBusEnabled { get; set; }

    public bool SignalREnabled { get; set; }

    public string SignalRHubPath { get; set; } = string.Empty;

    public DateTime UtcNow { get; set; }
}