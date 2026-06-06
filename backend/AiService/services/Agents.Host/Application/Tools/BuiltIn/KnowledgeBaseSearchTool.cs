using System.Text.Json;
using Frameworks.AgentToolAbstractions;
using System.ComponentModel;
using KnowledgeBase.InternalClient;
using KnowledgeBase.InternalClient.Models;
using Microsoft.SemanticKernel;

namespace Agents.Host.Application.Tools.BuiltIn;

public class KnowledgeBaseSearchTool : IAgentTool
{
    private readonly IKnowledgeBaseInternalClient _knowledgeBaseClient;
    private readonly AgentToolContextAccessor _contextAccessor;

    public KnowledgeBaseSearchTool(IKnowledgeBaseInternalClient knowledgeBaseClient, AgentToolContextAccessor contextAccessor)
    {
        _knowledgeBaseClient = knowledgeBaseClient;
        _contextAccessor = contextAccessor;
    }

    public string Name => "knowledge_base_search";

    public string Description => "Searches the knowledge base by natural language query and optional tags.";

    public string InputDescription => "Parameters: query(string, required), tags(string[], optional), top(int, optional, default 10).";

    public async Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        try
        {
            var query = AgentToolValueReader.GetRequiredString(parameters, "query");
            var tags = AgentToolValueReader.GetStringList(parameters, "tags").ToArray();
            var top = Math.Max(1, AgentToolValueReader.GetOptionalInt(parameters, "top", 10));

            return await SearchAsync(context, query, tags, top, cancellationToken);
        }
        catch (Exception ex)
        {
            return AgentToolExecutionResult.Fail(ex.Message);
        }
    }

    [KernelFunction("knowledge_base_search")]
    [Description("Searches the knowledge base by natural language query and optional tags.")]
    public Task<AgentToolExecutionResult> KnowledgeBaseSearchAsync(
        [Description("Natural language query used to search the knowledge base.")] string query,
        [Description("Optional tag filters to narrow the search scope.")] string[]? tags = null,
        [Description("Maximum number of results to return. Defaults to 10.")] int top = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return SearchAsync(_contextAccessor.Current, query, tags ?? Array.Empty<string>(), top, cancellationToken);
        }
        catch (Exception ex)
        {
            return Task.FromResult(AgentToolExecutionResult.Fail(ex.Message));
        }
    }

    private async Task<AgentToolExecutionResult> SearchAsync(AgentToolContext context, string query, IReadOnlyCollection<string> tags, int top, CancellationToken cancellationToken)
    {
        var results = await _knowledgeBaseClient.SearchAsync(new KnowledgeSearchRequestDto
        {
            AppId = context.AppId,
            Query = query,
            Tags = tags.ToList(),
            Top = Math.Max(1, top)
        });

        var content = results == null || results.Count == 0
            ? "No knowledge base results found."
            : string.Join(Environment.NewLine, results.Select(x => $"- {x.Title}: {x.Snippet}"));

        return AgentToolExecutionResult.Ok(content, results);
    }
}