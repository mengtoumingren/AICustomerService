using Conversation.Host.Application;
using Conversation.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Conversation.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.ApplicationOnly)]
public class CustomerConversationsController : ControllerBase
{
    private readonly IConversationService _conversationService;

    public CustomerConversationsController(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    [HttpGet("service-info")]
    public ActionResult<ConversationServiceInfoDto> GetServiceInfo()
    {
        return Ok(_conversationService.GetServiceInfo());
    }

    [HttpGet("session")]
    public async Task<IActionResult> GetConversationAsync([FromQuery] GetConversationRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.GetOrCreateConversationAsync(dto.AppId ?? string.Empty, dto.CustomerId ?? string.Empty, cancellationToken);
        return Ok(result);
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

    [HttpPost("messages")]
    public async Task<IActionResult> SendCustomerMessageAsync([FromBody] SendCustomerMessageDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.SendCustomerMessageAsync(dto, cancellationToken);
        return Ok(result);
    }

    [HttpPost("request-human-service")]
    public async Task<IActionResult> RequestHumanServiceAsync([FromBody] RequestHumanServiceDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.RequestHumanServiceAsync(dto, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{conversationSessionId:guid}/end-service")]
    public async Task<IActionResult> EndServiceAsync(Guid conversationSessionId, [FromBody] EndConversationServiceDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.EndServiceAsync(conversationSessionId, dto.EndType, dto.EndReasonType, dto.EndReasonContent, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }
}