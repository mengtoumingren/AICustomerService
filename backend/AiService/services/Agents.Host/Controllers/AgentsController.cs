using Agents.Host.Application;
using Agents.Host.Application.Dtos;
using Agents.Host.Application.Options;
using Agents.Host.Application.Skills;
using Agents.Host.Domain.Enums;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Agents.Host.Controllers;

[ApiController]
[Authorize(Policy = AiPolicies.PlatformOnly)]
[Route("api/[controller]")]
public class AgentsController : ControllerBase
{
    private readonly IAgentService _agentService;
    private readonly IAgentInvocationService _agentInvocationService;
    private readonly BuiltInSkillResolver _builtInSkillResolver;
    private readonly ICurrentUser _currentUser;
    private readonly string _generatePluginPrompt;
    private readonly string _generateSkillPrompt;

    public AgentsController(
        IAgentService agentService,
        IAgentInvocationService agentInvocationService,
        BuiltInSkillResolver builtInSkillResolver,
        ICurrentUser currentUser,
        IWebHostEnvironment env)
    {
        _agentService = agentService;
        _agentInvocationService = agentInvocationService;
        _builtInSkillResolver = builtInSkillResolver;
        _currentUser = currentUser;
        _generatePluginPrompt = System.IO.File.ReadAllText(
            System.IO.Path.Combine(env.ContentRootPath, "Prompts", "GeneratePluginPrompt.txt"));
        _generateSkillPrompt = System.IO.File.ReadAllText(
            System.IO.Path.Combine(env.ContentRootPath, "Prompts", "GenerateSkillPrompt.txt"));
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatusAsync(CancellationToken cancellationToken)
    {
        var result = await _agentService.GetInitializationStatusAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("workspace")]
    public async Task<IActionResult> GetWorkspaceAsync(CancellationToken cancellationToken)
    {
        var result = await _agentService.GetWorkspaceAsync(_currentUser.Id, _currentUser.Account, cancellationToken);
        return Ok(result);
    }

    [HttpGet("tools")]
    public async Task<IActionResult> GetToolsAsync([FromQuery] string? appId, CancellationToken cancellationToken)
    {
        var result = await _agentService.GetToolsAsync(appId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{appId}/tool-variables")]
    public async Task<IActionResult> GetAgentToolVariablesAsync(string appId, CancellationToken cancellationToken)
    {
        var result = await _agentService.GetAgentToolVariablesAsync(_currentUser.Id, appId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{appId}/tool-variables")]
    public async Task<IActionResult> CreateAgentToolVariableAsync(string appId, [FromBody] CreateAgentToolVariableDto dto, CancellationToken cancellationToken)
    {
        var result = await _agentService.CreateAgentToolVariableAsync(_currentUser.Id, appId, dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("tool-variables/{variableId:guid}")]
    public async Task<IActionResult> UpdateAgentToolVariableAsync(Guid variableId, [FromBody] UpdateAgentToolVariableDto dto, CancellationToken cancellationToken)
    {
        var result = await _agentService.UpdateAgentToolVariableAsync(_currentUser.Id, variableId, dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpDelete("tool-variables/{variableId:guid}")]
    public async Task<IActionResult> DeleteAgentToolVariableAsync(Guid variableId, CancellationToken cancellationToken)
    {
        var success = await _agentService.DeleteAgentToolVariableAsync(_currentUser.Id, variableId, cancellationToken);
        return success ? Ok() : NotFound();
    }

    [HttpGet("{appId}/skills")]
    public async Task<IActionResult> GetSkillsAsync(string appId, [FromQuery] AgentSkillScope? scope, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var result = await _agentService.GetSkillsAsync(_currentUser.Id, appId, scope, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("skills/{skillId:guid}")]
    public async Task<IActionResult> GetSkillAsync(Guid skillId, CancellationToken cancellationToken)
    {
        var result = await _agentService.GetSkillAsync(_currentUser.Id, skillId, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("{appId}/skills")]
    public async Task<IActionResult> CreateSkillAsync(string appId, [FromBody] CreateSkillDto dto, CancellationToken cancellationToken)
    {
        var result = await _agentService.CreateSkillAsync(_currentUser.Id, appId, dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("skills/{skillId:guid}")]
    public async Task<IActionResult> UpdateSkillAsync(Guid skillId, [FromBody] UpdateSkillDto dto, CancellationToken cancellationToken)
    {
        var result = await _agentService.UpdateSkillAsync(_currentUser.Id, skillId, dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpDelete("skills/{skillId:guid}")]
    public async Task<IActionResult> DeleteSkillAsync(Guid skillId, CancellationToken cancellationToken)
    {
        var success = await _agentService.DeleteSkillAsync(_currentUser.Id, skillId, cancellationToken);
        return success ? Ok() : NotFound();
    }

    [HttpPost("skills/{skillId:guid}/status")]
    public async Task<IActionResult> ChangeSkillStatusAsync(Guid skillId, [FromBody] ChangeSkillStatusDto dto, CancellationToken cancellationToken)
    {
        var success = await _agentService.ChangeSkillStatusAsync(_currentUser.Id, skillId, dto.Enable, cancellationToken);
        return success ? Ok() : NotFound();
    }

    [HttpGet("skills/built-in")]
    public IActionResult GetBuiltInSkillsAsync()
    {
        var result = _builtInSkillResolver.Resolve();
        return Ok(result);
    }

    [HttpPost("{appId}/invoke")]
    public async Task<IActionResult> InvokeAgentAsync(string appId, [FromBody] InvokeAgentRequestDto dto, CancellationToken cancellationToken)
    {
        dto.AppId = appId;
        dto.Account ??= _currentUser.Account;

        var requesterAccountId = _currentUser.Id == Guid.Empty ? (Guid?)null : _currentUser.Id;
        var result = await _agentInvocationService.InvokeAgentAsync(requesterAccountId, dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("{appId}/invoke/stream")]
    [Produces("text/event-stream")]
    public async Task InvokeAgentStreamAsync(string appId, [FromBody] InvokeAgentRequestDto dto, CancellationToken cancellationToken)
    {
        dto.AppId = appId;
        dto.Account ??= _currentUser.Account;

        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";

        var requesterAccountId = _currentUser.Id == Guid.Empty ? (Guid?)null : _currentUser.Id;
        await foreach (var chunk in _agentInvocationService.InvokeAgentStreamingAsync(requesterAccountId, dto, cancellationToken))
        {
            var payload = JsonSerializer.Serialize(chunk);
            await Response.WriteAsync($"data: {payload}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }

    [HttpPost("{appId}/generate-plugin")]
    public async Task<IActionResult> GeneratePluginAsync(string appId, [FromBody] GeneratePluginRequestDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Description))
        {
            return BadRequest("请输入插件需求描述。");
        }

        var invokeDto = new InvokeAgentRequestDto
        {
            AppId = appId,
            Scope =  AgentSkillScope.Agent | AgentSkillScope.Customer,
            Input = dto.Description,
            Account = _currentUser.Account,
            LoadSkills = false,
            History = new List<AgentConversationMessageDto>
            {
                new() { Role = "system", Content = _generatePluginPrompt }
            },
            Temperature = 0.3,
            MaxIterations = 1,
        };

        var requesterAccountId = _currentUser.Id == Guid.Empty ? (Guid?)null : _currentUser.Id;
        var agentResult = await _agentInvocationService.InvokeAgentAsync(requesterAccountId, invokeDto, cancellationToken);

        if (agentResult == null)
        {
            return BadRequest("生成失败，请稍后重试。");
        }

        var content = agentResult.Content;
        var result = new GeneratePluginResponseDto();

        // Step 2: Parse structured fields from generated content
        var nameMatch = Regex.Match(content, @"插件名称:\s*(.+)");
        if (nameMatch.Success) result.Name = nameMatch.Groups[1].Value.Trim();

        var descMatch = Regex.Match(content, @"插件描述:\s*(.+)");
        if (descMatch.Success) result.Description = descMatch.Groups[1].Value.Trim();

        var typesMatch = Regex.Match(content, @"消息类型:\s*(\[.+?\])");
        if (typesMatch.Success)
        {
            try { result.MessageTypes = JsonSerializer.Deserialize<List<string>>(typesMatch.Groups[1].Value) ?? new(); }
            catch { }
        }

        // Parse source code (between ```javascript and ```)
        var codeMatch = Regex.Match(content, @"```javascript\s*([\s\S]*?)```");
        if (codeMatch.Success)
        {
            result.SourceCode = codeMatch.Groups[1].Value.Trim();
        }
        else
        {
            // Fallback: try ```js
            codeMatch = Regex.Match(content, @"```js\s*([\s\S]*?)```");
            if (codeMatch.Success) result.SourceCode = codeMatch.Groups[1].Value.Trim();
        }

        // Parse prompt (SKILL.md section between --- markers before "源码:")
        var promptMatch = Regex.Match(content, @"---\s*\n[\s\S]*?\n---\s*\n[\s\S]*?(?=源码:|```)");
        if (promptMatch.Success)
        {
            result.Prompt = promptMatch.Value.Trim();
        }

        return Ok(result);
    }

    [HttpPost("{appId}/generate-skill")]
    public async Task<IActionResult> GenerateSkillAsync(string appId, [FromBody] GenerateSkillRequestDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Description))
        {
            return BadRequest("请输入技能需求描述。");
        }

        var invokeDto = new InvokeAgentRequestDto
        {
            AppId = appId,
            Scope = AgentSkillScope.Agent | AgentSkillScope.Customer,
            Input = dto.Description,
            Account = _currentUser.Account,
            LoadSkills = false,
            History = new List<AgentConversationMessageDto>
            {
                new() { Role = "system", Content = _generateSkillPrompt }
            },
            Temperature = 0.3,
            MaxIterations = 1,
        };

        var requesterAccountId = _currentUser.Id == Guid.Empty ? (Guid?)null : _currentUser.Id;
        var agentResult = await _agentInvocationService.InvokeAgentAsync(requesterAccountId, invokeDto, cancellationToken);

        if (agentResult == null)
        {
            return BadRequest("生成失败，请稍后重试。");
        }

        var content = agentResult.Content;

        // Strip outer markdown code fence if present
        const string Fence = "```";
        if (content.Contains(Fence))
        {
            var startMarker = content.IndexOf(Fence);
            var start = content.IndexOf('\n', startMarker);
            if (start > 0)
            {
                start += 1;
                var end = content.LastIndexOf(Fence);
                if (end > start)
                {
                    content = content[start..end].Trim();
                }
            }
        }

        // Step 2: Parse YAML frontmatter for name and description
        var result = new GenerateSkillResponseDto
        {
            Content = content,
            AvailableScopes = 3, // default to both Agent and Customer
        };

        var fmMatch = Regex.Match(content, @"^---\s*\n([\s\S]*?)\n---");
        if (fmMatch.Success)
        {
            var yaml = fmMatch.Groups[1].Value;
            var nameMatch = Regex.Match(yaml, @"name:\s*(.+)");
            if (nameMatch.Success) result.Name = nameMatch.Groups[1].Value.Trim().Trim('"');

            var descMatch = Regex.Match(yaml, @"description:\s*(.+)");
            if (descMatch.Success) result.Description = descMatch.Groups[1].Value.Trim().Trim('"');
        }

        return Ok(result);
    }

    private static T? TryExtractJsonFields<T>(string content, string[] fieldNames) where T : class, new()
    {
        try
        {
            var result = new T();
            var resultType = typeof(T);
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var field in fieldNames)
            {
                // Match "fieldName": "value" or "fieldName": value (for non-string values)
                var pattern = $"(?:\"{field}\")\\s*:\\s*\"([\\s\\S]*?)\"\\s*([,}}]|$)";
                var match = System.Text.RegularExpressions.Regex.Match(content, pattern);
                if (match.Success)
                {
                    var value = match.Groups[1].Value;
                    // Unescape JSON escape sequences
                    value = System.Text.RegularExpressions.Regex.Unescape(value);
                    dict[field] = value;
                }
                else
                {
                    // Try non-string value (number, bool, array)
                    var nonStringPattern = $"(?:\"{field}\")\\s*:\\s*([\\w\\[\\]\",\\s]+?)\\s*([,}}]|$)";
                    var nonStringMatch = System.Text.RegularExpressions.Regex.Match(content, nonStringPattern);
                    if (nonStringMatch.Success)
                    {
                        dict[field] = nonStringMatch.Groups[1].Value.Trim();
                    }
                }
            }

            // Map extracted values to the DTO properties
            foreach (var kvp in dict)
            {
                var prop = resultType.GetProperty(kvp.Key, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase);
                if (prop != null && prop.CanWrite)
                {
                    if (prop.PropertyType == typeof(string))
                    {
                        prop.SetValue(result, kvp.Value);
                    }
                    else if (prop.PropertyType == typeof(int))
                    {
                        if (int.TryParse(kvp.Value, out var intVal))
                            prop.SetValue(result, intVal);
                    }
                    else if (prop.PropertyType == typeof(List<string>))
                    {
                        // Parse JSON array like ["a", "b"]
                        var trimmed = kvp.Value.Trim();
                        if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
                        {
                            var items = trimmed[1..^1].Split(',')
                                .Select(s => s.Trim().Trim('"'))
                                .Where(s => s.Length > 0)
                                .ToList();
                            prop.SetValue(result, items);
                        }
                    }
                }
            }

            return result;
        }
        catch
        {
            return null;
        }
    }
}