using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Conversation.Host.Domain.Enums;

namespace Conversation.Host.Domain.Entities;

public class ConversationMessage
{
    public const string DefaultMessageType = ConversationMessageTypes.Text;

    private static readonly JsonSerializerOptions MessageContentSerializerOptions = new(JsonSerializerDefaults.Web);

    [Key]
    public long Id { get; private set; }

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    public Guid ConversationSessionId { get; private set; }

    [Required]
    [MaxLength(100)]
    public string CustomerId { get; private set; } = string.Empty;

    public ConversationParticipantType SenderType { get; private set; }

    [Required]
    [MaxLength(100)]
    public string SenderId { get; private set; } = string.Empty;

    [Required]
    public string MessageContent { get; private set; } = string.Empty;

    public DateTime SentAtUtc { get; private set; } = DateTime.UtcNow;

    public Guid? RelatedServiceRecordId { get; private set; }

    protected ConversationMessage()
    {
    }

    public static ConversationMessage Create(
        string appId,
        Guid conversationSessionId,
        string customerId,
        ConversationParticipantType senderType,
        string senderId,
        string messageContent,
        Guid? relatedServiceRecordId = null,
        DateTime? sentAtUtc = null)
    {
        return Create(
            appId,
            conversationSessionId,
            customerId,
            senderType,
            senderId,
            DefaultMessageType,
            messageContent,
            relatedServiceRecordId,
            sentAtUtc);
    }

    public static ConversationMessage Create(
        string appId,
        Guid conversationSessionId,
        string customerId,
        ConversationParticipantType senderType,
        string senderId,
        string messageType,
        string messageContent,
        Guid? relatedServiceRecordId = null,
        DateTime? sentAtUtc = null)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        if (conversationSessionId == Guid.Empty)
        {
            throw new InvalidOperationException("ConversationSessionId is required.");
        }

        if (string.IsNullOrWhiteSpace(customerId))
        {
            throw new InvalidOperationException("CustomerId is required.");
        }

        if (string.IsNullOrWhiteSpace(senderId))
        {
            throw new InvalidOperationException("SenderId is required.");
        }

        if (string.IsNullOrWhiteSpace(messageType))
        {
            throw new InvalidOperationException("MessageType is required.");
        }

        if (string.IsNullOrWhiteSpace(messageContent))
        {
            throw new InvalidOperationException("MessageContent is required.");
        }

        var normalizedMessageContent = messageContent.Trim();

        return new ConversationMessage
        {
            AppId = appId.Trim(),
            ConversationSessionId = conversationSessionId,
            CustomerId = customerId.Trim(),
            SenderType = senderType,
            SenderId = senderId.Trim(),
            MessageContent = SerializeMessageContent(messageType, normalizedMessageContent),
            SentAtUtc = sentAtUtc ?? DateTime.UtcNow,
            RelatedServiceRecordId = relatedServiceRecordId
        };
    }

    private static string SerializeMessageContent(string messageType, string messageContent)
    {
        return JsonSerializer.Serialize(new MessagePayload(messageType.Trim(), messageContent), MessageContentSerializerOptions);
    }

    public sealed record MessagePayload(string MessageType, string Content);
}