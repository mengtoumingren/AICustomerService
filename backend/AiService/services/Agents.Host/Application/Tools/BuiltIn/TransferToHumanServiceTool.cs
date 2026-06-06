using System.ComponentModel;
using System.Text.Json;
using Frameworks.AgentToolAbstractions;
using Conversation.InternalClient;
using Conversation.InternalClient.Models;
using Microsoft.SemanticKernel;

namespace Agents.Host.Application.Tools.BuiltIn;

public class TransferToHumanServiceTool : IAgentTool
{
    private readonly IConversationInternalClient _conversationClient;
    private readonly AgentToolContextAccessor _contextAccessor;

    public TransferToHumanServiceTool(IConversationInternalClient conversationClient, AgentToolContextAccessor contextAccessor)
    {
        _conversationClient = conversationClient;
        _contextAccessor = contextAccessor;
    }

    public string Name => "transfer_to_human_service";

    public string Description => "Transfers the current conversation to a human service agent. The customer will be queued for human service. IMPORTANT: Before calling this tool, you MUST first ask the customer to confirm that they want to be transferred to human service. Only proceed with this tool after receiving explicit confirmation from the customer.";

    public string InputDescription => "No additional parameters required. Session ID is automatically retrieved from the current conversation context. IMPORTANT: Confirm with the customer before invoking this tool.";

    public async Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        return await TransferAsync(context, cancellationToken);
    }

    [KernelFunction("transfer_to_human_service")]
    [Description("Transfers the current conversation to a human service agent. The customer will be queued for human service. IMPORTANT: Before calling this function, you MUST first ask the customer to confirm that they want to be transferred to human service. Only proceed after receiving explicit confirmation.")]
    public async Task<AgentToolExecutionResult> TransferToHumanServiceAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await TransferAsync(_contextAccessor.Current, cancellationToken);
        }
        catch (Exception ex)
        {
            return AgentToolExecutionResult.Fail(ex.Message);
        }
    }

    private async Task<AgentToolExecutionResult> TransferAsync(AgentToolContext context, CancellationToken cancellationToken)
    {
        if (!context.ExtensionData.TryGetValue("sessionId", out var sessionId) || string.IsNullOrWhiteSpace(sessionId))
        {
            return AgentToolExecutionResult.Fail("Session ID is not available. This tool can only be used within an active conversation session.");
        }

        if (!Guid.TryParse(sessionId, out var parsedSessionId))
        {
            return AgentToolExecutionResult.Fail("Invalid Session ID format.");
        }

        var customerId = context.Account;
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return AgentToolExecutionResult.Fail("Customer ID is not available.");
        }

        var result = await _conversationClient.RequestHumanServiceAsync(new RequestHumanServiceDto
        {
            AppId = context.AppId,
            ConversationSessionId = parsedSessionId,
            CustomerId = customerId
        });

        if (result == null)
        {
            return AgentToolExecutionResult.Fail("Failed to request human service: no response from service.");
        }

        return AgentToolExecutionResult.Ok(
            $"Successfully transferred to human service. Queue entry ID: {result.Id}, Session ID: {result.ConversationSessionId}",
            result);
    }
}
