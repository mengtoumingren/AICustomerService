using System.Text.Json;
using Frameworks.AgentToolAbstractions;
using System.ComponentModel;
using KnowledgeBase.InternalClient;
using KnowledgeBase.InternalClient.Models;
using Microsoft.SemanticKernel;

namespace Agents.Host.Application.Tools.BuiltIn;

public class ConversationMessageSearchTool : IAgentTool
{
    private readonly IKnowledgeBaseInternalClient _knowledgeBaseClient;
    private readonly AgentToolContextAccessor _contextAccessor;

    public ConversationMessageSearchTool(IKnowledgeBaseInternalClient knowledgeBaseClient, AgentToolContextAccessor contextAccessor)
    {
        _knowledgeBaseClient = knowledgeBaseClient;
        _contextAccessor = contextAccessor;
    }

    public string Name => "conversation_message_search";

    public string Description => "Searches conversation messages by natural language query within the current session.";

    public string InputDescription => "Parameters: query(string, required), top(int, optional, default 10).";

    public async Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        try
        {
            var query = AgentToolValueReader.GetRequiredString(parameters, "query");
            var top = Math.Max(1, AgentToolValueReader.GetOptionalInt(parameters, "top", 10));

            return await SearchAsync(context, query, top, cancellationToken);
        }
        catch (Exception ex)
        {
            return AgentToolExecutionResult.Fail(ex.Message);
        }
    }

    [KernelFunction("conversation_message_search")]
    [Description("Searches conversation messages by natural language query within the current session.")]
    public Task<AgentToolExecutionResult> ConversationMessageSearchAsync(
        [Description("Natural language query used to search conversation messages.")] string query,
        [Description("Maximum number of results to return. Defaults to 10.")] int top = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return SearchAsync(_contextAccessor.Current, query, top, cancellationToken);
        }
        catch (Exception ex)
        {
            return Task.FromResult(AgentToolExecutionResult.Fail(ex.Message));
        }
    }

    private async Task<AgentToolExecutionResult> SearchAsync(AgentToolContext context, string query, int top, CancellationToken cancellationToken)
    {
        if (!context.ExtensionData.TryGetValue("sessionId", out var sessionId) || string.IsNullOrWhiteSpace(sessionId))
        {
            return AgentToolExecutionResult.Fail("Session ID is not available. This tool can only be used within an active conversation session.");
        }

        var results = await _knowledgeBaseClient.SearchVectorIndexAsync(new VectorIndexSearchRequestDto
        {
            AppId = context.AppId,
            CollectionSuffix = $"conversation_message_{sessionId}",
            Query = query,
            Top = Math.Max(1, top)
        });

        var content = results == null || results.Count == 0
            ? "No matching conversation messages found."
            : string.Join(Environment.NewLine, results.Select(x =>
            {
                var role = x.Payload?.GetValueOrDefault("role")?.ToString() ?? "unknown";
                var messageId = x.Payload?.GetValueOrDefault("messageId")?.ToString() ?? "0";
                var sentAt = x.Payload?.GetValueOrDefault("sentAtUtc")?.ToString() ?? "";
                var messageContent = x.Payload?.GetValueOrDefault("messageContent")?.ToString() ?? "N/A";
                return $"[{role}] (id={messageId}, score={x.Score:F3}, sentAt={sentAt}): {messageContent}";
            }));

        return AgentToolExecutionResult.Ok(content, results);
    }
}
