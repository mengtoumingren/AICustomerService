using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Teams.Host.Application;

namespace Teams.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class TeamsStatisticsController : ControllerBase
{
    private readonly ITeamStatisticsService _teamStatisticsService;
    private readonly ICurrentUser _currentUser;

    public TeamsStatisticsController(ITeamStatisticsService teamStatisticsService, ICurrentUser currentUser)
    {
        _teamStatisticsService = teamStatisticsService;
        _currentUser = currentUser;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var result = await _teamStatisticsService.GetSummaryAsync(_currentUser.Id);
        return Ok(result);
    }

    [HttpGet("members")]
    public async Task<IActionResult> GetMembers()
    {
        var result = await _teamStatisticsService.GetMembersAsync(_currentUser.Id);
        return Ok(result);
    }
}
