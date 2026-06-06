using System.ComponentModel;
using System.Text.Json;
using Frameworks.AgentToolAbstractions;
using Ticket.InternalClient;
using Ticket.InternalClient.Models;
using Microsoft.SemanticKernel;

namespace Agents.Host.Application.Tools.BuiltIn;

public class GetTicketDetailTool : IAgentTool, IAgentToolScope
{
    private readonly ITicketInternalClient _ticketClient;
    private readonly AgentToolContextAccessor _contextAccessor;

    public GetTicketDetailTool(ITicketInternalClient ticketClient, AgentToolContextAccessor contextAccessor)
    {
        _ticketClient = ticketClient;
        _contextAccessor = contextAccessor;
    }

    public string Name => "get_ticket_detail";

    public string Description => "【内部客服专用】根据工单号（TicketNumber）查询工单的详细信息，包括工单状态、优先级、内容以及所有的服务回复记录。";

    public AgentToolScope Scope => AgentToolScope.Agent;

    public string InputDescription => """
        {
            "ticket_number": "工单号（必填，例如：202605231234）"
        }
        """;

    public async Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        var ticketNumber = parameters.TryGetValue("ticket_number", out var element) ? element.GetString() ?? "" : "";
        return await GetTicketDetailInternalAsync(ticketNumber);
    }

    [KernelFunction("get_ticket_detail")]
    [Description("【内部客服专用】根据工单号（TicketNumber）查询工单的详细信息，包括工单状态、优先级、内容以及所有的服务回复记录。")]
    public async Task<AgentToolExecutionResult> GetTicketDetailAsync(
        [Description("工单号（必填）")] string ticket_number = "",
        CancellationToken cancellationToken = default)
    {
        return await GetTicketDetailInternalAsync(ticket_number);
    }

    private async Task<AgentToolExecutionResult> GetTicketDetailInternalAsync(string ticketNumber)
    {
        if (string.IsNullOrWhiteSpace(ticketNumber))
        {
            return AgentToolExecutionResult.Fail("缺少必填参数：ticket_number（工单号）。");
        }

        try
        {
            var result = await _ticketClient.GetByNumberAsync(ticketNumber);
            if (result == null)
            {
                return AgentToolExecutionResult.Fail($"未找到工单号为 '{ticketNumber}' 的工单。");
            }

            var replyCount = result.Replies?.Count ?? 0;
            var content = $"""
                工单信息：
                - 工单编号：{result.TicketNumber}
                - 标题：{result.Title}
                - 内容：{result.Content}
                - 状态：{result.Status}
                - 优先级：{result.Priority}
                - 客户：{result.CustomerId ?? "未知"}
                - 分配客服：{result.AssignedAgentUserId ?? "未分配"}
                - 创建时间：{result.CreatedAtUtc:yyyy-MM-dd HH:mm:ss}
                - 回复记录数：{replyCount}
                """;

            if (replyCount > 0 && result.Replies != null)
            {
                content += "\n\n回复记录：";
                foreach (var reply in result.Replies)
                {
                    var agentLabel = reply.IsFromSystem ? "系统" : $"客服({reply.AgentUserId})";
                    content += $"\n- [{reply.CreatedAtUtc:yyyy-MM-dd HH:mm:ss}] {agentLabel}: {reply.Content}";
                }
            }

            return AgentToolExecutionResult.Ok(content, result);
        }
        catch (Exception ex)
        {
            return AgentToolExecutionResult.Fail($"查询工单详情失败：{ex.Message}");
        }
    }
}
