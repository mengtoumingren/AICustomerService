using Conversation.Host.Application;
using Conversation.Host.Application.Dtos;
using Conversation.Host.Domain.Enums;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace Conversation.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class AgentConversationsController : ControllerBase
{
    private readonly IConversationService _conversationService;
    private readonly ICurrentUser _currentUser;

    public AgentConversationsController(IConversationService conversationService, ICurrentUser currentUser)
    {
        _conversationService = conversationService;
        _currentUser = currentUser;
    }

    [HttpGet("service-info")]
    public ActionResult<ConversationServiceInfoDto> GetServiceInfo()
    {
        return Ok(_conversationService.GetServiceInfo());
    }

    [HttpGet("{conversationSessionId:guid}")]
    public async Task<IActionResult> GetSessionAsync(Guid conversationSessionId, CancellationToken cancellationToken = default)
    {
        var result = await _conversationService.GetSessionAsync(conversationSessionId, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("{conversationSessionId:guid}/messages")]
    public async Task<IActionResult> GetMessagesAsync(Guid conversationSessionId, [FromQuery] GetConversationMessagesRequestDto request, CancellationToken cancellationToken = default)
    {
        var result = await _conversationService.GetMessagesAsync(conversationSessionId, request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("read-state")]
    public async Task<IActionResult> UpdateReadStateAsync([FromBody] UpdateReadStateDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.UpdateReadStateAsync(dto, cancellationToken);
        return Ok(result);
    }

    [HttpGet("queue")]
    public async Task<IActionResult> GetQueueAsync([FromQuery] string appId, [FromQuery] HumanServiceDispatchStatus? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var agentUserId = status == HumanServiceDispatchStatus.Dispatched
            ? NormalizeAgentUserId()
            : null;
        var result = await _conversationService.GetQueueAsync(appId, agentUserId, status, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpPost("queue/manual-dispatch")]
    public async Task<IActionResult> ManualDispatchAsync([FromBody] ManualDispatchRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.ManualDispatchAsync(dto.AppId, dto.QueueEntryId, dto.AgentUserId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("queue/claim")]
    public async Task<IActionResult> ClaimHumanServiceAsync([FromBody] ClaimHumanServiceDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.ClaimHumanServiceAsync(dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("queue/claim-next")]
    public async Task<IActionResult> ClaimNextHumanServiceAsync([FromBody] ClaimNextHumanServiceDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.ClaimNextHumanServiceAsync(dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("messages")]
    public async Task<IActionResult> SendAgentMessageAsync([FromBody] SendAgentMessageDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.SendAgentMessageAsync(dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("{conversationSessionId:guid}/end-service")]
    public async Task<IActionResult> EndServiceAsync(Guid conversationSessionId, [FromBody] EndConversationServiceDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.EndServiceAsync(conversationSessionId, dto.EndType, dto.EndReasonType, dto.EndReasonContent, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("active-sessions")]
    public async Task<IActionResult> GetActiveAgentSessionsAsync([FromQuery] string appId, CancellationToken cancellationToken)
    {
        var result = await _conversationService.GetActiveAgentSessionsAsync(appId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("sessions")]
    public async Task<IActionResult> GetAppConversationSessionsAsync([FromQuery] string? appId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null, CancellationToken cancellationToken = default)
    {
        var result = await _conversationService.GetAppConversationSessionsAsync(appId, page, pageSize, status, cancellationToken);
        return Ok(result);
    }

    [HttpGet("service-records")]
    public async Task<IActionResult> GetAppServiceRecordsAsync([FromQuery] string appId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _conversationService.GetAppServiceRecordsAsync(appId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{conversationSessionId:guid}/service-records")]
    public async Task<IActionResult> GetServiceRecordsAsync(Guid conversationSessionId, CancellationToken cancellationToken)
    {
        var result = await _conversationService.GetServiceRecordsAsync(conversationSessionId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("service-records/{serviceRecordId:guid}/messages")]
    public async Task<IActionResult> GetServiceRecordMessagesAsync(Guid serviceRecordId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _conversationService.GetServiceRecordMessagesAsync(serviceRecordId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpPost("ai/analyze")]
    public async Task<IActionResult> AnalyzeMessageAsync([FromBody] AnalyzeConversationMessageDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.AnalyzeMessageAsync(dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("ai/analyze/stream")]
    [Produces("text/event-stream")]
    public async Task AnalyzeMessageStreamAsync([FromBody] AnalyzeConversationMessageDto dto, CancellationToken cancellationToken)
    {
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";

        await WriteChunkAsync(new StreamChunkDto
        {
            Type = "started",
            Content = string.Empty,
            IsCompleted = false,
            TimestampUtc = DateTime.UtcNow
        }, cancellationToken);

        var result = await _conversationService.AnalyzeMessageAsync(dto, cancellationToken);
        if (result != null)
        {
            await WriteChunkAsync(new StreamChunkDto
            {
                Type = "content",
                Content = result.OutputMessage.MessageContent,
                IsCompleted = false,
                TimestampUtc = DateTime.UtcNow
            }, cancellationToken);
        }

        await WriteChunkAsync(new StreamChunkDto
        {
            Type = "completed",
            Content = result?.OutputMessage.MessageContent ?? string.Empty,
            IsCompleted = true,
            TimestampUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    private string NormalizeAgentUserId()
    {
        var resolved = string.IsNullOrWhiteSpace(_currentUser.SubjectId) ? _currentUser.Id.ToString() : _currentUser.SubjectId;
        if (string.IsNullOrWhiteSpace(resolved))
        {
            throw new InvalidOperationException("AgentUserId is required.");
        }
        return resolved.Trim();
    }

    private async Task WriteChunkAsync(StreamChunkDto dto, CancellationToken cancellationToken)
    {
        await Response.WriteAsync($"data: {JsonSerializer.Serialize(dto)}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}