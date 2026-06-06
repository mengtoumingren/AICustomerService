using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.Mvc;
using Ticket.Host.Application;
using Ticket.Host.Application.Dtos;
using Ticket.Host.Domain.Enums;

namespace Ticket.Host.Controllers;

[ApiController]
[Route("api/internal/[controller]")]
[ServiceAuthorize]
public class InternalTicketsController : ControllerBase
{
    private readonly ITicketService _ticketService;

    public InternalTicketsController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    [HttpGet("pending-dispatch")]
    public async Task<IActionResult> GetPendingDispatch([FromQuery] string appId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.ListPendingDispatchTicketsAsync(appId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpPost("auto-dispatch")]
    public async Task<IActionResult> AutoDispatch([FromQuery] string appId, CancellationToken cancellationToken)
    {
        await _ticketService.AutoDispatchAsync(appId, cancellationToken);
        return Ok();
    }

    [HttpGet("by-number/{ticketNumber}")]
    public async Task<IActionResult> GetByNumber(string ticketNumber, [FromQuery] string? customerId = null, CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.GetTicketByNumberAsync(ticketNumber, customerId, cancellationToken);
        if (result == null)
            return NotFound(new { message = $"Ticket with number '{ticketNumber}' not found." });
        return Ok(result);
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] CreateTicketDto dto, CancellationToken cancellationToken)
    {
        var result = await _ticketService.CreateTicketAsync(dto, cancellationToken);
        return Ok(result);
    }
}
