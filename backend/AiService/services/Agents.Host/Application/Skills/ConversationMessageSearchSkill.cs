using Agents.Host.Domain.Enums;

namespace Agents.Host.Application.Skills;

public class ConversationMessageSearchSkill : BuiltInSkill
{
    public override string Name => "conversation_message_search";

    public override string Description => "Guidelines for searching conversation history to provide context-aware responses.";

    public override string Content => $"""
        When you need to reference or recall previous messages in the current conversation, use the `conversation_message_search` tool to retrieve relevant historical messages.

        Follow these guidelines:

        1. **When to search**: Use `conversation_message_search` when:
           - The user refers to something mentioned earlier in the conversation (e.g., "as I said before", "like last time").
           - You need to understand the full context of a topic that was discussed across multiple messages.
           - The user asks a follow-up question that depends on earlier information.
           - You want to confirm details from past messages before responding.

        2. **How to search**: Write a natural language query that captures the key information you're looking for. Be specific:
           - For product issues: "customer reported login problem"
           - For order inquiries: "order shipping address question"
           - For previous solutions: "what was suggested for the refund issue"

        3. **Review results**: The tool returns matching messages ranked by relevance.
           - Pay attention to the `role` field (user/assistant/agent) to understand who said what.
           - Use the `score` to gauge relevance — higher scores are more relevant.
           - Use the `sentAtUtc` timestamp to understand the message sequence.

        4. **Combine with context**: Use the retrieved history together with the current conversation context to give informed, coherent responses.

        Important guidelines:
        - Search in the same language as the current conversation.
        - If the first search doesn't find what you need, try rephrasing the query with different keywords.
        - This tool only searches within the current session's messages, not across different conversations.
        """;

    public override AgentSkillScope AvailableScopes => AgentSkillScope.Agent | AgentSkillScope.Customer;
}
