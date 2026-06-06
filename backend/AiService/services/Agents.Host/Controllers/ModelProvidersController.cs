using Agents.Host.Application;
using Agents.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agents.Host.Controllers;

[ApiController]
[Authorize(Policy = AiPolicies.PlatformOnly)]
[Route("api/Agents/model-providers")]
public class ModelProvidersController : ControllerBase
{
    private readonly IModelProviderService _modelProviderService;
    private readonly IAgentCallRecordService _agentCallRecordService;

    public ModelProvidersController(IModelProviderService modelProviderService, IAgentCallRecordService agentCallRecordService)
    {
        _modelProviderService = modelProviderService;
        _agentCallRecordService = agentCallRecordService;
    }

    [HttpGet("call-usage")]
    public async Task<IActionResult> GetCallUsageAsync([FromQuery] string appId, CancellationToken cancellationToken = default)
    {
        var result = await _agentCallRecordService.GetUsageForDisplayAsync(appId, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetListAsync(
        [FromQuery] string? appId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _modelProviderService.GetListAsync(appId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _modelProviderService.GetByIdAsync(id, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateModelProviderPayload payload, CancellationToken cancellationToken = default)
    {
        var result = await _modelProviderService.CreateAsync(payload, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsync(Guid id, [FromBody] UpdateModelProviderPayload payload, CancellationToken cancellationToken = default)
    {
        var result = await _modelProviderService.UpdateAsync(id, payload, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var success = await _modelProviderService.DeleteAsync(id, cancellationToken);
            return success ? Ok() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatusAsync(Guid id, [FromBody] ChangeModelProviderStatusDto dto, CancellationToken cancellationToken = default)
    {
        var success = await _modelProviderService.ChangeStatusAsync(id, dto.Enable, cancellationToken);
        return success ? Ok() : NotFound();
    }

    [HttpGet("enabled")]
    public async Task<IActionResult> GetEnabledProviderAsync([FromQuery] string appId, CancellationToken cancellationToken = default)
    {
        var result = await _modelProviderService.GetEnabledProviderAsync(appId, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }
}
