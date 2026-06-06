using Applications.Host.Application;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Applications.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class ApplicationsStatisticsController : ControllerBase
{
    private readonly IApplicationStatisticsService _applicationStatisticsService;
    private readonly ICurrentUser _currentUser;

    public ApplicationsStatisticsController(IApplicationStatisticsService applicationStatisticsService, ICurrentUser currentUser)
    {
        _applicationStatisticsService = applicationStatisticsService;
        _currentUser = currentUser;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var result = await _applicationStatisticsService.GetSummaryAsync(_currentUser.Id);
        return Ok(result);
    }
}
