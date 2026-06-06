using Frameworks.Authentication;
using KnowledgeBase.Host.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBase.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class KnowledgeBaseStatisticsController : ControllerBase
{
    private readonly IKnowledgeBaseStatisticsService _knowledgeBaseStatisticsService;
    private readonly ICurrentUser _currentUser;

    public KnowledgeBaseStatisticsController(IKnowledgeBaseStatisticsService knowledgeBaseStatisticsService, ICurrentUser currentUser)
    {
        _knowledgeBaseStatisticsService = knowledgeBaseStatisticsService;
        _currentUser = currentUser;
    }

    [HttpGet("app-summary/{appId}")]
    public async Task<IActionResult> GetAppSummary(string appId)
    {
        var result = await _knowledgeBaseStatisticsService.GetAppSummaryAsync(appId);
        return Ok(result);
    }
}
