using Agents.Host.Application;
using Agents.Host.Application.Dtos;
using Agents.Host.Domain.Enums;
using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.Mvc;

namespace Agents.Host.Controllers;

[ApiController]
[ServiceAuthorize]
[Route("api/internal/[controller]")]
public class InternalAgentsController : ControllerBase
{
    private readonly IAgentService _agentService;
    private readonly IAgentInvocationService _agentInvocationService;

    public InternalAgentsController(IAgentService agentService, IAgentInvocationService agentInvocationService)
    {
        _agentService = agentService;
        _agentInvocationService = agentInvocationService;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatusAsync(CancellationToken cancellationToken)
    {
        var result = await _agentService.GetInitializationStatusAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("tools/execute")]
    public async Task<IActionResult> ExecuteToolAsync([FromBody] ExecuteToolRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _agentService.ExecuteToolAsync(dto, cancellationToken);
        return Ok(result);
    }

    [HttpGet("skills/enabled")]
    public async Task<IActionResult> GetEnabledSkillsAsync([FromQuery] string appId, [FromQuery] AgentSkillScope scope, CancellationToken cancellationToken)
    {
        var result = await _agentService.GetEnabledSkillsAsync(appId, scope, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// 调用智能体
    /// </summary>
    /// <param name="dto">
    /// 必填字段：<br/>
    /// - AppId: 应用 ID（用于权限校验和技能加载，不可为空）<br/>
    /// - Input: 用户输入内容<br/>
    /// 选填字段：<br/>
    /// - Scope: 调用范围（Customer/Agent），影响可用技能<br/>
    /// - Account: 用户账号<br/>
    /// - MaxIterations: 最大迭代次数<br/>
    /// - Temperature: 模型温度参数<br/>
    /// - History: 对话历史<br/>
    /// - LoadSkills: 是否加载技能（默认 true）<br/>
    /// - DisableTools: 是否禁用工具（默认 false）
    /// </param>
    [HttpPost("invoke")]
    public async Task<IActionResult> InvokeAgentAsync([FromBody] InvokeAgentRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _agentInvocationService.InvokeAgentAsync(dto.RequesterAccountIdOrNull(), dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }
}