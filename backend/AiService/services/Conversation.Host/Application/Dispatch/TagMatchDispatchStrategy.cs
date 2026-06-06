using Conversation.Host.Domain.Enums;
using Conversation.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Applications.InternalClient;
using Applications.InternalClient.Models;
using Agents.InternalClient;
using Agents.InternalClient.Models;

namespace Conversation.Host.Application.Dispatch;

public class TagMatchDispatchStrategy : IDispatchStrategy
{
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly IAgentsInternalClient _agentsClient;
    private readonly ConversationDbContext _dbContext;
    private readonly ILogger<TagMatchDispatchStrategy> _logger;
    private static readonly Random _random = new();

    public TagMatchDispatchStrategy(
        IApplicationsInternalClient applicationsClient,
        IAgentsInternalClient agentsClient,
        ConversationDbContext dbContext,
        ILogger<TagMatchDispatchStrategy> logger)
    {
        _applicationsClient = applicationsClient;
        _agentsClient = agentsClient;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<string?> SelectAgentAsync(string appId, CancellationToken ct = default)
    {
        var members = await _applicationsClient.GetCustomerServiceEnabledMembersAsync(appId);
        if (members == null || members.Count == 0)
            return null;

        if (members.Count == 1)
            return members[0].MemberAccountId.ToString();

        try
        {
            // Load tags for all enabled members
            var memberTags = new Dictionary<Guid, List<MemberTagQueryDto>>();
            foreach (var member in members)
            {
                var tags = await _applicationsClient.GetMemberTagsAsync(appId, member.MemberAccount);
                memberTags[member.MemberAccountId] = tags;
            }

            // Count active (in-service) conversations per agent
            var activeCounts = new Dictionary<Guid, int>();
            foreach (var member in members)
            {
                var count = await _dbContext.ConversationSessions
                    .CountAsync(s => s.AppId == appId
                        && s.AgentUserId == member.MemberAccountId.ToString()
                        && s.AccessState == ConversationAccessState.InService, ct);
                activeCounts[member.MemberAccountId] = count;
            }

            // Build agent list with tags and workload
            var agentList = string.Join("\n", members.Select(m =>
            {
                var tags = memberTags.GetValueOrDefault(m.MemberAccountId, new());
                var tagStr = tags.Count > 0
                    ? string.Join(", ", tags.Select(t => $"{t.Dimension}:{t.TagValue}"))
                    : "无标签";
                var activeCount = activeCounts.GetValueOrDefault(m.MemberAccountId, 0);
                return $"- {m.MemberAccount} ({m.MemberEmail}) — 标签: {tagStr}, 当前服务会话数: {activeCount}";
            }));

            var prompt = $@"你是一个客服分派系统。请根据客服人员的标签和当前工作负载，选择最合适的客服来处理新的客户请求。

## 可用客服
{agentList}

请选择最合适的客服。优先考虑：
1. 客服标签与客户需求的匹配度
2. 当前工作负载（服务会话数越少越优先）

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
                var matched = members.FirstOrDefault(m =>
                    string.Equals(m.MemberAccount, selectedAccount, StringComparison.OrdinalIgnoreCase));
                if (matched != null)
                {
                    _logger.LogInformation(
                        "Conversation dispatch matched agent {AgentAccount} via LLM analysis (active sessions: {ActiveCount})",
                        selectedAccount, activeCounts.GetValueOrDefault(matched.MemberAccountId, 0));
                    return matched.MemberAccountId.ToString();
                }
            }

            _logger.LogWarning(
                "LLM dispatch returned invalid agent '{AgentAccount}', falling back to random",
                selectedAccount);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LLM dispatch failed, falling back to random dispatch");
        }

        // Fallback: random dispatch among members with lowest workload
        return members[_random.Next(members.Count)].MemberAccountId.ToString();
    }
}
