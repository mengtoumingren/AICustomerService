using Conversation.Host.Application;
using Conversation.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Conversation.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ConversationPluginsController : ControllerBase
{
    private readonly IConversationPluginService _pluginService;

    public ConversationPluginsController(IConversationPluginService pluginService)
    {
        _pluginService = pluginService;
    }

    /// <summary>
    /// 获取插件列表（不含提示词和源码）。
    /// </summary>
    [Authorize(Policy = AiPolicies.PlatformOnly)]
    [HttpGet]
    public async Task<IActionResult> GetActivePluginsAsync([FromQuery] string appId, [FromQuery] bool includeDisabled = false, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            return BadRequest("appId is required.");
        }

        var plugins = await _pluginService.GetActivePluginsAsync(appId, includeDisabled, cancellationToken);
        return Ok(plugins);
    }

    /// <summary>
    /// 获取启用的插件源码列表（供前端动态加载 JS 使用）。
    /// </summary>
    [AllowAnonymous]
    [HttpGet("sources")]
    public async Task<IActionResult> GetPluginSourcesAsync([FromQuery] string appId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            return BadRequest("appId is required.");
        }

        var sources = await _pluginService.GetActivePluginSourcesAsync(appId, cancellationToken);
        return Ok(sources);
    }

    /// <summary>
    /// 获取插件详情（含提示词和源码）。
    /// </summary>
    [Authorize(Policy = AiPolicies.PlatformOnly)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var plugin = await _pluginService.GetByIdAsync(id, cancellationToken);
        return plugin == null ? NotFound() : Ok(plugin);
    }

    /// <summary>
    /// 创建插件（管理后台使用）。
    /// </summary>
    [Authorize(Policy = AiPolicies.PlatformOnly)]
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateConversationPluginDto dto, CancellationToken cancellationToken)
    {
        var plugin = await _pluginService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetActivePluginsAsync), new { appId = dto.AppId }, plugin);
    }

    /// <summary>
    /// 更新插件。
    /// </summary>
    [Authorize(Policy = AiPolicies.PlatformOnly)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsync(Guid id, [FromBody] UpdateConversationPluginDto dto, CancellationToken cancellationToken)
    {
        var plugin = await _pluginService.UpdateAsync(id, dto, cancellationToken);
        return plugin == null ? NotFound() : Ok(plugin);
    }

    /// <summary>
    /// 更新插件启用状态。
    /// </summary>
    [Authorize(Policy = AiPolicies.PlatformOnly)]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatusAsync(Guid id, [FromBody] UpdatePluginStatusDto dto, CancellationToken cancellationToken)
    {
        var plugin = await _pluginService.UpdateStatusAsync(id, dto, cancellationToken);
        return plugin == null ? NotFound() : Ok(plugin);
    }

    /// <summary>
    /// 删除插件。
    /// </summary>
    [Authorize(Policy = AiPolicies.PlatformOnly)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _pluginService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
