using Conversation.Host.Application;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Conversation.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class ConversationsStatisticsController : ControllerBase
{
    private readonly IConversationStatisticsService _conversationStatisticsService;
    private readonly ICurrentUser _currentUser;

    public ConversationsStatisticsController(IConversationStatisticsService conversationStatisticsService, ICurrentUser currentUser)
    {
        _conversationStatisticsService = conversationStatisticsService;
        _currentUser = currentUser;
    }

    [HttpGet("app-summary/{appId}")]
    public async Task<IActionResult> GetAppSummary(string appId)
    {
        var result = await _conversationStatisticsService.GetAppSummaryAsync(appId);
        return Ok(result);
    }
}
