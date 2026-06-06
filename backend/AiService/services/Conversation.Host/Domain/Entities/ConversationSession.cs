using System.ComponentModel.DataAnnotations;
using Conversation.Host.Domain.Enums;

namespace Conversation.Host.Domain.Entities;

public class ConversationSession
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string CustomerId { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime LastConversationAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime? LastServedAtUtc { get; private set; }

    public Guid? LatestServiceRecordId { get; private set; }

    public ConversationAccessState AccessState { get; private set; } = ConversationAccessState.None;

    public ConversationSessionStatus Status { get; private set; } = ConversationSessionStatus.Active;

    [MaxLength(100)]
    public string AgentUserId { get; private set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    public bool IsCustomerOnline { get; private set; }

    public DateTime? LastOnlineAtUtc { get; private set; }

    public DateTime? LastOfflineAtUtc { get; private set; }

    protected ConversationSession()
    {
    }

    public static ConversationSession Create(string appId, string customerId)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        if (string.IsNullOrWhiteSpace(customerId))
        {
            throw new InvalidOperationException("CustomerId is required.");
        }

        var now = DateTime.UtcNow;
        return new ConversationSession
        {
            AppId = appId.Trim(),
            CustomerId = customerId.Trim(),
            CreatedAtUtc = now,
            LastConversationAtUtc = now,
            UpdatedAtUtc = now,
            AccessState = ConversationAccessState.None,
            Status = ConversationSessionStatus.Active
        };
    }

    public void TouchConversation(DateTime? timestampUtc = null)
    {
        LastConversationAtUtc = timestampUtc ?? DateTime.UtcNow;
        UpdatedAtUtc = LastConversationAtUtc;

        if (Status == ConversationSessionStatus.Ended)
        {
            Status = ConversationSessionStatus.Active;
        }
    }

    public void MarkQueued()
    {
        AccessState = ConversationAccessState.Queueing;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void CancelQueue()
    {
        AccessState = ConversationAccessState.None;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void StartService(string agentUserId, Guid serviceRecordId, DateTime? timestampUtc = null)
    {
        if (string.IsNullOrWhiteSpace(agentUserId))
        {
            throw new InvalidOperationException("AgentUserId is required.");
        }

        var now = timestampUtc ?? DateTime.UtcNow;
        AccessState = ConversationAccessState.InService;
        AgentUserId = agentUserId.Trim();
        LatestServiceRecordId = serviceRecordId;
        LastServedAtUtc = now;
        LastConversationAtUtc = now;
        UpdatedAtUtc = now;
        Status = ConversationSessionStatus.Active;
    }

    public void SetCustomerOnline(bool isOnline)
    {
        IsCustomerOnline = isOnline;
        var now = DateTime.UtcNow;
        if (isOnline)
        {
            LastOnlineAtUtc = now;
        }
        else
        {
            LastOfflineAtUtc = now;
        }
        UpdatedAtUtc = now;
    }

    public void CompleteService(DateTime? timestampUtc = null)
    {
        var now = timestampUtc ?? DateTime.UtcNow;
        AccessState = ConversationAccessState.None;
        AgentUserId = string.Empty;
        LastServedAtUtc = now;
        UpdatedAtUtc = now;
    }

    public void EndConversation(DateTime? timestampUtc = null)
    {
        var now = timestampUtc ?? DateTime.UtcNow;
        AccessState = ConversationAccessState.None;
        AgentUserId = string.Empty;
        LastServedAtUtc = now;
        UpdatedAtUtc = now;
        Status = ConversationSessionStatus.Ended;
    }

    public void RecordServiceMessage(DateTime? timestampUtc = null)
    {
        var now = timestampUtc ?? DateTime.UtcNow;
        LastServedAtUtc = now;
        LastConversationAtUtc = now;
        UpdatedAtUtc = now;
        Status = ConversationSessionStatus.Active;
    }
}