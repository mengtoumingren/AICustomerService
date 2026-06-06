using Agents.Host.Application;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agents.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class AgentsStatisticsController : ControllerBase
{
    private readonly IAgentStatisticsService _agentStatisticsService;
    private readonly ICurrentUser _currentUser;

    public AgentsStatisticsController(IAgentStatisticsService agentStatisticsService, ICurrentUser currentUser)
    {
        _agentStatisticsService = agentStatisticsService;
        _currentUser = currentUser;
    }

    [HttpGet("skill-summary/{appId}")]
    public async Task<IActionResult> GetSkillSummary(string appId)
    {
        var result = await _agentStatisticsService.GetSkillSummaryAsync(appId);
        return Ok(result);
    }
}
