using System.ComponentModel;
using System.Text.Json;
using Frameworks.AgentToolAbstractions;
using Ticket.InternalClient;
using Ticket.InternalClient.Models;
using Microsoft.SemanticKernel;

namespace Agents.Host.Application.Tools.BuiltIn;

public class CreateTicketTool : IAgentTool
{
    private readonly ITicketInternalClient _ticketClient;
    private readonly AgentToolContextAccessor _contextAccessor;

    public CreateTicketTool(ITicketInternalClient ticketClient, AgentToolContextAccessor contextAccessor)
    {
        _ticketClient = ticketClient;
        _contextAccessor = contextAccessor;
    }

    public string Name => "create_ticket";

    public string Description => "当用户需要人工处理或提交反馈时，创建工单。适用于AI无法解决的问题、用户投诉、建议反馈、需要人工审核等场景。";

    public string InputDescription => """
        {
            "title": "工单标题（必填，简短描述问题）",
            "description": "工单内容（必填，详细描述问题、反馈内容或表单数据）"
        }
        """;

    public async Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        var title = parameters.TryGetValue("title", out var titleElement) ? titleElement.GetString() ?? "" : "";
        var description = parameters.TryGetValue("description", out var descElement) ? descElement.GetString() ?? "" : "";
        return await CreateTicketInternalAsync(context, title, description, cancellationToken);
    }

    [KernelFunction("create_ticket")]
    [Description("当用户需要人工处理或提交反馈时，创建工单。适用于AI无法解决的问题、用户投诉、建议反馈、需要人工审核等场景。")]
    public async Task<AgentToolExecutionResult> CreateTicketAsync(
        [Description("工单标题（必填，简短描述问题）")] string title = "",
        [Description("工单内容（必填，详细描述问题、反馈内容或表单数据）")] string description = "",
        CancellationToken cancellationToken = default)
    {
        var context = _contextAccessor.Current;
        return await CreateTicketInternalAsync(context, title, description, cancellationToken);
    }

    private async Task<AgentToolExecutionResult> CreateTicketInternalAsync(AgentToolContext context, string title, string description, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return AgentToolExecutionResult.Fail("缺少必填参数：title（工单标题）。");
        }

        var request = new CreateTicketDto
        {
            AppId = context.AppId,
            ConversationSessionId = context.ExtensionData.TryGetValue("sessionId", out var sessionId) && Guid.TryParse(sessionId, out var parsedId) ? parsedId : null,
            CustomerId = context.Account ?? context.ExternalUserId,
            Title = title,
            Content = description,
        };

        try
        {
            var result = await _ticketClient.CreateAsync(request);
            if (result == null)
            {
                return AgentToolExecutionResult.Fail("工单创建失败，服务返回空结果。");
            }

            var content = $"工单已创建成功。工单编号：{result.TicketNumber}，当前状态：{result.Status}。";
            return AgentToolExecutionResult.Ok(content, result);
        }
        catch (Exception ex)
        {
            return AgentToolExecutionResult.Fail($"工单创建失败：{ex.Message}");
        }
    }
}
