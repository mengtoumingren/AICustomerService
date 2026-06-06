using System.ComponentModel.DataAnnotations;
using Conversation.Host.Domain.Enums;

namespace Conversation.Host.Domain.Entities;

public class AiAssistantMessage
{
    [Key]
    public long Id { get; private set; }

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    public Guid ConversationSessionId { get; private set; }

    public AiAssistantRole Role { get; private set; }

    [Required]
    [MaxLength(100)]
    public string RoleId { get; private set; } = string.Empty;

    [Required]
    public string MessageContent { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected AiAssistantMessage()
    {
    }

    public static AiAssistantMessage Create(string appId, Guid conversationSessionId, AiAssistantRole role, string roleId, string messageContent)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        if (conversationSessionId == Guid.Empty)
        {
            throw new InvalidOperationException("ConversationSessionId is required.");
        }

        if (string.IsNullOrWhiteSpace(roleId))
        {
            throw new InvalidOperationException("RoleId is required.");
        }

        if (string.IsNullOrWhiteSpace(messageContent))
        {
            throw new InvalidOperationException("MessageContent is required.");
        }

        return new AiAssistantMessage
        {
            AppId = appId.Trim(),
            ConversationSessionId = conversationSessionId,
            Role = role,
            RoleId = roleId.Trim(),
            MessageContent = messageContent.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}