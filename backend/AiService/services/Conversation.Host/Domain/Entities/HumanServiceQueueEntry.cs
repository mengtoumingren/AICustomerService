using System.ComponentModel.DataAnnotations;
using Conversation.Host.Domain.Enums;

namespace Conversation.Host.Domain.Entities;

public class HumanServiceQueueEntry
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    public Guid ConversationSessionId { get; private set; }

    [Required]
    [MaxLength(100)]
    public string CustomerId { get; private set; } = string.Empty;

    public DateTime RequestedAtUtc { get; private set; } = DateTime.UtcNow;

    public HumanServiceDispatchStatus DispatchStatus { get; private set; } = HumanServiceDispatchStatus.PendingDispatch;

    [MaxLength(100)]
    public string? AssignedAgentUserId { get; private set; }

    public DateTime? DispatchedAtUtc { get; private set; }

    protected HumanServiceQueueEntry()
    {
    }

    public static HumanServiceQueueEntry Create(string appId, Guid conversationSessionId, string customerId)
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

        return new HumanServiceQueueEntry
        {
            AppId = appId.Trim(),
            ConversationSessionId = conversationSessionId,
            CustomerId = customerId.Trim(),
            RequestedAtUtc = DateTime.UtcNow
        };
    }

    public void MarkDispatched(string agentUserId)
    {
        if (string.IsNullOrWhiteSpace(agentUserId))
            throw new InvalidOperationException("AgentUserId is required.");

        DispatchStatus = HumanServiceDispatchStatus.Dispatched;
        AssignedAgentUserId = agentUserId.Trim();
        DispatchedAtUtc = DateTime.UtcNow;
    }

    public void MarkPendingManualDispatch()
    {
        DispatchStatus = HumanServiceDispatchStatus.PendingManualDispatch;
    }
}