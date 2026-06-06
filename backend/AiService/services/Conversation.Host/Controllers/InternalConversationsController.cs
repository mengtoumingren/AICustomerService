using Conversation.Host.Application;
using Conversation.Host.Application.Dtos;
using Conversation.Host.Domain.Entities;
using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.Mvc;

namespace Conversation.Host.Controllers;

[ApiController]
[Route("api/internal/[controller]")]
[ServiceAuthorize]
public class InternalConversationsController : ControllerBase
{
    private readonly IConversationService _conversationService;

    public InternalConversationsController(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    [HttpGet("service-info")]
    public ActionResult<ConversationServiceInfoDto> GetServiceInfo()
    {
        return Ok(_conversationService.GetServiceInfo());
    }

    [HttpPost("request-human-service")]
    public async Task<IActionResult> RequestHumanServiceAsync([FromBody] RequestHumanServiceDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.RequestHumanServiceAsync(dto, cancellationToken);
        return Ok(result);
    }

    [HttpPost("send-system-message")]
    public async Task<IActionResult> SendSystemMessageAsync([FromBody] SendSystemMessageDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.SendCustomerMessageAsync(new SendCustomerMessageDto
        {
            AppId = dto.AppId,
            CustomerId = dto.CustomerId,
            MessageContent = dto.MessageContent,
        }, cancellationToken);
        return Ok(result);
    }

    [HttpPost("send-agent-message")]
    public async Task<IActionResult> SendAgentMessageAsync([FromBody] SendAgentMessageDto dto, CancellationToken cancellationToken)
    {
        var result = await _conversationService.SendAgentMessageTrustedAsync(dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }
}

public class SendSystemMessageDto
{
    public string AppId { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string MessageContent { get; set; } = string.Empty;
}