namespace Frameworks.AuditLog.Abstractions.Constants;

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
    public const string ApplicationStatusChanged = "ApplicationStatusChanged";
    public const string AppMemberAdded = "AppMemberAdded";
    public const string AppMemberRemoved = "AppMemberRemoved";
    public const string AppMemberStatusChanged = "AppMemberStatusChanged";
    public const string AppMemberAdminChanged = "AppMemberAdminChanged";
    public const string ClientLoginConfigUpdated = "ClientLoginConfigUpdated";
    public const string ApplicationConfigUpdated = "ApplicationConfigUpdated";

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
    public const string MessageSensitiveDetected = "MessageSensitiveDetected";

    // Ticket
    public const string TicketCreated = "TicketCreated";
    public const string TicketProcessed = "TicketProcessed";
    public const string TicketClosed = "TicketClosed";
    public const string TicketCancelled = "TicketCancelled";
}
