using System.ComponentModel.DataAnnotations;
using Conversation.Host.Domain.Enums;

namespace Conversation.Host.Domain.Entities;

public class ConversationReadState
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    public Guid ConversationSessionId { get; private set; }

    public ConversationParticipantType UserType { get; private set; }

    [Required]
    [MaxLength(100)]
    public string UserId { get; private set; } = string.Empty;

    public long LatestReadMessageId { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected ConversationReadState()
    {
    }

    public static ConversationReadState Create(string appId, Guid conversationSessionId, ConversationParticipantType userType, string userId, long latestReadMessageId)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        if (conversationSessionId == Guid.Empty)
        {
            throw new InvalidOperationException("ConversationSessionId is required.");
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("UserId is required.");
        }

        return new ConversationReadState
        {
            AppId = appId.Trim(),
            ConversationSessionId = conversationSessionId,
            UserType = userType,
            UserId = userId.Trim(),
            LatestReadMessageId = latestReadMessageId,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    public void UpdateLatestReadMessageId(long latestReadMessageId)
    {
        if (latestReadMessageId < LatestReadMessageId)
        {
            return;
        }

        LatestReadMessageId = latestReadMessageId;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}