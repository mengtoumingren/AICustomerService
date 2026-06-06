using Applications.Host.Application;
using Applications.Host.Application.Dtos;
using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.Mvc;

namespace Applications.Host.Controllers;

[ApiController]
[Route("api/internal/[controller]")]
[ServiceAuthorize]
public class InternalApplicationsController : ControllerBase
{
    private readonly IApplicationService _applicationService;
    private readonly IPiiDetectionConfigurationService _piiConfigurationService;
    private readonly IPiiDetectionService _piiDetectionService;

    public InternalApplicationsController(
        IApplicationService applicationService,
        IPiiDetectionConfigurationService piiConfigurationService,
        IPiiDetectionService piiDetectionService)
    {
        _applicationService = applicationService;
        _piiConfigurationService = piiConfigurationService;
        _piiDetectionService = piiDetectionService;
    }

    [HttpGet("config")]
    public async Task<IActionResult> GetConfig([FromQuery] string appId)
    {
        var result = await _applicationService.GetApplicationConfigByAppIdAsync(appId);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("access")]
    public async Task<IActionResult> GetAccess([FromQuery] string appId, [FromQuery] Guid? requesterAccountId)
    {
        var result = await _applicationService.GetApplicationAccessAsync(appId, requesterAccountId);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("pii-rules")]
    public async Task<IActionResult> GetEnabledPiiRules([FromQuery] string appId)
    {
        var result = await _piiConfigurationService.GetEnabledRulesByAppIdAsync(appId);
        return Ok(result);
    }

    [HttpPost("pii-detect")]
    public async Task<IActionResult> DetectPii([FromBody] PiiDetectRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _piiDetectionService.DetectAsync(dto.AppId, dto.Content, cancellationToken);
        return Ok(result);
    }

    [HttpGet("aggregated-framing-domains")]
    public async Task<IActionResult> GetAggregatedFramingDomains()
    {
        var result = await _applicationService.GetAggregatedFramingDomainsAsync();
        return Ok(result);
    }
}