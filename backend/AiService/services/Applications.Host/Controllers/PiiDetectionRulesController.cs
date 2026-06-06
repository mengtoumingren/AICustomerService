using Applications.Host.Application;
using Applications.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Applications.Host.Controllers;

[ApiController]
[Route("api/Applications/{applicationId:guid}/pii-rules")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class PiiDetectionRulesController : ControllerBase
{
    private readonly IPiiDetectionConfigurationService _piiService;
    private readonly ICurrentUser _currentUser;

    public PiiDetectionRulesController(IPiiDetectionConfigurationService piiService, ICurrentUser currentUser)
    {
        _piiService = piiService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetRules(Guid applicationId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _piiService.GetRulesAsync(_currentUser.Id, applicationId, page, pageSize);
        return Ok(result);
    }

    [HttpGet("{ruleId:guid}")]
    public async Task<IActionResult> GetRule(Guid applicationId, Guid ruleId)
    {
        var result = await _piiService.GetRuleAsync(_currentUser.Id, applicationId, ruleId);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRule(Guid applicationId, [FromBody] CreatePiiDetectionRuleDto dto)
    {
        var result = await _piiService.CreateRuleAsync(_currentUser.Id, applicationId, dto);
        return Ok(result);
    }

    [HttpPut("{ruleId:guid}")]
    public async Task<IActionResult> UpdateRule(Guid applicationId, Guid ruleId, [FromBody] UpdatePiiDetectionRuleDto dto)
    {
        var result = await _piiService.UpdateRuleAsync(_currentUser.Id, applicationId, ruleId, dto);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpDelete("{ruleId:guid}")]
    public async Task<IActionResult> DeleteRule(Guid applicationId, Guid ruleId)
    {
        var success = await _piiService.DeleteRuleAsync(_currentUser.Id, applicationId, ruleId);
        return success ? Ok() : NotFound();
    }

    [HttpPatch("{ruleId:guid}/status")]
    public async Task<IActionResult> ChangeRuleStatus(Guid applicationId, Guid ruleId, [FromQuery] bool enable)
    {
        var success = await _piiService.ChangeRuleStatusAsync(_currentUser.Id, applicationId, ruleId, enable);
        return success ? Ok() : NotFound();
    }
}
