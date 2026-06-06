using Agents.Host.Application;
using Agents.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agents.Host.Controllers;

[ApiController]
[Authorize(Policy = AiPolicies.PlatformOnly)]
[Route("api/Agents/custom-tools")]
public class CustomToolsController : ControllerBase
{
    private readonly ICustomToolService _customToolService;

    public CustomToolsController(ICustomToolService customToolService)
    {
        _customToolService = customToolService;
    }

    [HttpGet]
    public async Task<IActionResult> GetListAsync(
        [FromQuery] string? appId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _customToolService.GetListAsync(appId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromForm] CreateCustomToolPayload payload,
        IFormFile packageFile,
        CancellationToken cancellationToken)
    {
        if (packageFile == null || packageFile.Length == 0)
            return BadRequest("Package file is required.");

        using var stream = new MemoryStream();
        await packageFile.CopyToAsync(stream, cancellationToken);
        var fileBytes = stream.ToArray();

        var result = await _customToolService.CreateAsync(payload, fileBytes, packageFile.FileName, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateInfoAsync(
        Guid id,
        [FromBody] UpdateCustomToolInfoPayload payload,
        CancellationToken cancellationToken)
    {
        var result = await _customToolService.UpdateInfoAsync(id, payload, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("{id:guid}/package")]
    public async Task<IActionResult> UpdatePackageAsync(
        Guid id,
        [FromForm] UpdateCustomToolPackagePayload payload,
        IFormFile packageFile,
        CancellationToken cancellationToken)
    {
        if (packageFile == null || packageFile.Length == 0)
            return BadRequest("Package file is required.");

        using var stream = new MemoryStream();
        await packageFile.CopyToAsync(stream, cancellationToken);
        var fileBytes = stream.ToArray();

        var result = await _customToolService.UpdatePackageAsync(id, payload, fileBytes, packageFile.FileName, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var success = await _customToolService.DeleteAsync(id, cancellationToken);
        return success ? Ok() : NotFound();
    }

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatusAsync(Guid id, [FromBody] ChangeCustomToolStatusDto dto, CancellationToken cancellationToken)
    {
        var success = await _customToolService.ChangeStatusAsync(id, dto.Enable, cancellationToken);
        return success ? Ok() : NotFound();
    }
}
