namespace Auditlog.Host.Domain.Enums;

public static class AuditActionTypes
{
    // Identity
    public const string UserLogin = "UserLogin";
    public const string UserLogout = "UserLogout";
    public const string UserCreated = "UserCreated";
    public const string UserUpdated = "UserUpdated";
    public const string UserDeleted = "UserDeleted";

    // Teams
    public const string TeamCreated = "TeamCreated";
    public const string TeamUpdated = "TeamUpdated";
    public const string MemberInvited = "MemberInvited";
    public const string MemberRemoved = "MemberRemoved";

    // Applications
    public const string ApplicationCreated = "ApplicationCreated";
    public const string ApplicationUpdated = "ApplicationUpdated";
    public const string ApplicationDeleted = "ApplicationDeleted";

    // KnowledgeBase
    public const string KnowledgeBaseCreated = "KnowledgeBaseCreated";
    public const string KnowledgeBaseUpdated = "KnowledgeBaseUpdated";
    public const string KnowledgeBaseDeleted = "KnowledgeBaseDeleted";

    // Agents
    public const string AgentCreated = "AgentCreated";
    public const string AgentUpdated = "AgentUpdated";
    public const string AgentDeleted = "AgentDeleted";

    // Conversation
    public const string ConversationCreated = "ConversationCreated";
    public const string ConversationClosed = "ConversationClosed";
    public const string MessageSent = "MessageSent";
    public const string HumanHandover = "HumanHandover";
}
