using System.ComponentModel.DataAnnotations;
using Conversation.Host.Domain.Enums;

namespace Conversation.Host.Domain.Entities;

public class ConversationServiceRecord
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    public Guid ConversationSessionId { get; private set; }

    [Required]
    [MaxLength(100)]
    public string AgentUserId { get; private set; } = string.Empty;

    public DateTime StartedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime? EndedAtUtc { get; private set; }

    public ServiceEndType? EndType { get; private set; }

    public ServiceEndReasonType? EndReasonType { get; private set; }

    [MaxLength(500)]
    public string? EndReasonContent { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected ConversationServiceRecord()
    {
    }

    public static ConversationServiceRecord Create(string appId, Guid conversationSessionId, string agentUserId)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        if (conversationSessionId == Guid.Empty)
        {
            throw new InvalidOperationException("ConversationSessionId is required.");
        }

        if (string.IsNullOrWhiteSpace(agentUserId))
        {
            throw new InvalidOperationException("AgentUserId is required.");
        }

        var now = DateTime.UtcNow;
        return new ConversationServiceRecord
        {
            AppId = appId.Trim(),
            ConversationSessionId = conversationSessionId,
            AgentUserId = agentUserId.Trim(),
            StartedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void Complete(ServiceEndType endType, ServiceEndReasonType? endReasonType = null, string? endReasonContent = null, DateTime? endedAtUtc = null)
    {
        EndType = endType;
        EndReasonType = endReasonType;
        EndReasonContent = endReasonContent;
        EndedAtUtc = endedAtUtc ?? DateTime.UtcNow;
        UpdatedAtUtc = EndedAtUtc.Value;
    }
}