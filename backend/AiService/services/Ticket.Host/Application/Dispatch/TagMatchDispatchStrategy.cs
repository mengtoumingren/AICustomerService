using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ticket.Host.Domain.Enums;
using Ticket.Host.Infrastructure.Data;
using Applications.InternalClient;
using Applications.InternalClient.Models;
using Agents.InternalClient;
using Agents.InternalClient.Models;

namespace Ticket.Host.Application.Dispatch;

public class TagMatchDispatchStrategy : ITicketDispatchStrategy
{
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly IAgentsInternalClient _agentsClient;
    private readonly TicketDbContext _dbContext;
    private readonly ILogger<TagMatchDispatchStrategy> _logger;
    private static readonly Random _random = new();

    public TagMatchDispatchStrategy(
        IApplicationsInternalClient applicationsClient,
        IAgentsInternalClient agentsClient,
        TicketDbContext dbContext,
        ILogger<TagMatchDispatchStrategy> logger)
    {
        _applicationsClient = applicationsClient;
        _agentsClient = agentsClient;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Guid?> SelectAgentAsync(
        string appId,
        string ticketTitle,
        string ticketContent,
        List<ServiceEnabledMemberDto> enabledMembers,
        CancellationToken ct = default)
    {
        if (enabledMembers.Count == 0)
            return null;

        if (enabledMembers.Count == 1)
            return enabledMembers[0].MemberAccountId;

        try
        {
            // Load tags for all enabled members
            var memberTags = new Dictionary<Guid, List<MemberTagQueryDto>>();
            foreach (var member in enabledMembers)
            {
                var tags = await _applicationsClient.GetMemberTagsAsync(appId, member.MemberAccount) ?? new();
                memberTags[member.MemberAccountId] = tags;
            }

            // Count pending/processing tickets per agent (workload)
            var workloadCounts = new Dictionary<Guid, int>();
            foreach (var member in enabledMembers)
            {
                var count = await _dbContext.Tickets
                    .CountAsync(t => t.AppId == appId
                        && t.AssignedAgentUserId == member.MemberAccountId.ToString()
                        && (t.Status == TicketStatus.PendingProcess || t.Status == TicketStatus.Processing), ct);
                workloadCounts[member.MemberAccountId] = count;
            }

            // Build agent prompt with tags and workload
            var agentList = string.Join("\n", enabledMembers.Select(m =>
            {
                var tags = memberTags.GetValueOrDefault(m.MemberAccountId, new());
                var tagStr = tags.Count > 0
                    ? string.Join(", ", tags.Select(t => $"{t.Dimension}:{t.TagValue}"))
                    : "无标签";
                var workload = workloadCounts.GetValueOrDefault(m.MemberAccountId, 0);
                return $"- {m.MemberAccount} ({m.MemberEmail}) — 标签: {tagStr}, 当前待处理工单数: {workload}";
            }));

            var prompt = $@"你是一个工单分派系统。请根据工单内容和客服人员的标签及当前工作负载，选择最合适的客服来处理该工单。

## 工单信息
标题: {ticketTitle}
内容: {ticketContent}

## 可用客服
{agentList}

请选择最合适的客服。优先考虑：
1. 客服标签与工单内容的匹配度
2. 当前工作负载（待处理工单数越少越优先）

请只回复最合适的客服账号名称，不要包含其他任何内容。";

            var response = await _agentsClient.InvokeAgentAsync(new InvokeAgentRequestDto
            {
                AppId = appId,
                Scope = AgentSkillScopeClient.None,
                Input = prompt,
                MaxIterations = 1,
                Temperature = 0,
                LoadSkills = false,
                DisableTools = true,
            });

            var selectedAccount = response?.Content?.Trim();
            if (!string.IsNullOrEmpty(selectedAccount))
            {
                var matched = enabledMembers.FirstOrDefault(m =>
                    string.Equals(m.MemberAccount, selectedAccount, StringComparison.OrdinalIgnoreCase));
                if (matched != null)
                {
                    _logger.LogInformation(
                        "Agent dispatch matched {AgentAccount} for ticket '{TicketTitle}' via LLM analysis",
                        selectedAccount, ticketTitle);
                    return matched.MemberAccountId;
                }
            }

            _logger.LogWarning(
                "LLM dispatch returned invalid agent '{AgentAccount}' for ticket '{TicketTitle}', falling back to random",
                selectedAccount, ticketTitle);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "LLM dispatch failed for ticket '{TicketTitle}', falling back to random dispatch",
                ticketTitle);
        }

        // Fallback: random dispatch
        return enabledMembers[_random.Next(enabledMembers.Count)].MemberAccountId;
    }
}
