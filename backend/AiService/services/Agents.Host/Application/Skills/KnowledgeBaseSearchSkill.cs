using Agents.Host.Domain.Enums;

namespace Agents.Host.Application.Skills;

/// <summary>
/// Built-in skill that instructs the AI on how to effectively use the
/// knowledge base search tool to answer user questions.
/// </summary>
public class KnowledgeBaseSearchSkill : BuiltInSkill
{
    public override string Name => "knowledge_base_search";

    public override string Description => "Guidelines for searching the knowledge base to answer customer inquiries.";

    public override string Content => $"""
        When a user asks a question that may be answered by the knowledge base, follow these steps:

        1. **Determine the search scope**: Identify key terms, product names, or issue types from the user's question.
        2. **Search the knowledge base**: Use the `knowledge_base_search` tool with a concise query. Start with the most specific terms.
        3. **Review results**: Check if the search results directly address the user's question.
           - If results are relevant: Summarize the answer using the knowledge base content.
           - If results are insufficient: Refine the search query with different terms or broader keywords.
        4. **Cite sources**: When using knowledge base content, mention the category or topic area the information came from.
        5. **Fallback**: If multiple searches do not yield a satisfactory answer, acknowledge the limitation to the user and suggest they contact a human agent for further assistance.

        Important guidelines:
        - Always search before guessing. The knowledge base is the primary source of product information.
        - Use natural language queries — avoid overly technical search syntax.
        - If the user asks in Chinese, search in Chinese for best results.
        - For time-sensitive or account-specific issues (refunds, order status), escalate to a human agent after providing available general information.
        """;

    public override AgentSkillScope AvailableScopes => AgentSkillScope.Agent | AgentSkillScope.Customer;
}
