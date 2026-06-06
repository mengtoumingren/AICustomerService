using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ticket.Host.Application;
using Ticket.Host.Application.Dtos;
using Ticket.Host.Domain.Enums;
using Applications.InternalClient;
using Applications.InternalClient.Models;

namespace Ticket.Host.Controllers;

[ApiController]
[Route("api/app/{appId}/tickets")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _ticketService;
    private readonly ICurrentUser _currentUser;
    private readonly IApplicationsInternalClient _applicationsClient;

    public TicketsController(
        ITicketService ticketService,
        ICurrentUser currentUser,
        IApplicationsInternalClient applicationsClient)
    {
        _ticketService = ticketService;
        _currentUser = currentUser;
        _applicationsClient = applicationsClient;
    }

    private async Task EnsureAdminAsync(string appId)
    {
        var admins = await _applicationsClient.GetAdminMembersAsync(appId) ?? new();
        var currentUserId = _currentUser.Id.ToString();
        if (!admins.Any(a => a.MemberAccountId.ToString() == currentUserId || a.MemberAccount == _currentUser.Account))
            throw new UnauthorizedAccessException("Only application admins can perform this action. Application owners have all permissions.");
    }

    [HttpPost]
    public async Task<IActionResult> Create(string appId, [FromBody] CreateTicketDto dto, CancellationToken cancellationToken)
    {
        dto.AppId = appId;
        dto.CustomerId = _currentUser.Account;
        var result = await _ticketService.CreateTicketAsync(dto, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> List(string appId, [FromQuery] TicketStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        await EnsureAdminAsync(appId);
        var result = await _ticketService.ListTicketsAsync(appId, status, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{ticketId:guid}")]
    public async Task<IActionResult> Get(Guid ticketId, CancellationToken cancellationToken)
    {
        var result = await _ticketService.GetTicketAsync(ticketId, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("{ticketId:guid}/accept")]
    public async Task<IActionResult> Accept(Guid ticketId, CancellationToken cancellationToken)
    {
        var result = await _ticketService.AcceptTicketAsync(ticketId, _currentUser.Id.ToString(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{ticketId:guid}/process")]
    public async Task<IActionResult> Process(Guid ticketId, [FromBody] ProcessTicketDto dto, CancellationToken cancellationToken)
    {
        dto.TicketId = ticketId;
        dto.AgentUserId = _currentUser.Id.ToString();
        var result = await _ticketService.ProcessTicketAsync(dto, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{ticketId:guid}/reply")]
    public async Task<IActionResult> AddReply(Guid ticketId, [FromBody] AddTicketReplyDto dto, CancellationToken cancellationToken)
    {
        dto.TicketId = ticketId;
        var result = await _ticketService.AddReplyAsync(ticketId, dto.Content, dto.Note, _currentUser.Id.ToString(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{ticketId:guid}/close")]
    public async Task<IActionResult> Close(Guid ticketId, CancellationToken cancellationToken)
    {
        var result = await _ticketService.CloseTicketAsync(ticketId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{ticketId:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid ticketId, CancellationToken cancellationToken)
    {
        var result = await _ticketService.CancelTicketAsync(ticketId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{ticketId:guid}/dispatch")]
    public async Task<IActionResult> Dispatch(string appId, Guid ticketId, [FromQuery] Guid agentUserId, CancellationToken cancellationToken)
    {
        await EnsureAdminAsync(appId);
        var result = await _ticketService.ManualDispatchAsync(ticketId, agentUserId.ToString(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{ticketId:guid}/set-auto-dispatch")]
    public async Task<IActionResult> SetAutoDispatch(string appId, Guid ticketId, CancellationToken cancellationToken)
    {
        await EnsureAdminAsync(appId);
        var result = await _ticketService.SetPendingAutoDispatchAsync(ticketId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("my")]
    public async Task<IActionResult> MyTickets(string appId, [FromQuery] TicketStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.ListAgentTicketsAsync(appId, _currentUser.Id.ToString(), status, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search(string appId, [FromQuery] string ticketNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ticketNumber))
            return Ok(null as TicketDto);
        var result = await _ticketService.SearchTicketByNumberAsync(appId, ticketNumber, cancellationToken);
        return Ok(result);
    }

    [HttpGet("pending-dispatch")]
    public async Task<IActionResult> PendingDispatch(string appId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        await EnsureAdminAsync(appId);
        var result = await _ticketService.ListPendingDispatchTicketsAsync(appId, page, pageSize, cancellationToken);
        return Ok(result);
    }
}
