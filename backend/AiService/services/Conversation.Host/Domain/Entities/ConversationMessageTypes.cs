namespace Conversation.Host.Domain.Entities;

/// <summary>
/// Defines the serialized message content types stored in ConversationMessage.MessageContent.
/// Keep values stable because frontend rendering and historical replay may depend on them.
/// </summary>
public static class ConversationMessageTypes
{
    public const string Text = "text";

    public const string SystemTip = "system-tip";

    public const string SystemTipHumanOrdering = "system-tip-human-ordering";

    public const string SystemTipHumanServicing = "system-tip-human-servicing";

    public const string SystemTipHumanServiceEnded = "system-tip-human-service-ended";

    public const string SystemTipConversationEnded = "system-tip-conversation-ended";

    public const string SystemTipHumanQueueCancelled = "system-tip-human-queue-cancelled";

    public const string SystemStatus = "system-status";

    public const string SystemStatusCustomerOnline = "system-status-customer-online";

    public const string SystemStatusCustomerOffline = "system-status-customer-offline";
}