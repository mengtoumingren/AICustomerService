using System.ComponentModel;
using System.Text.Json;
using System.Text.RegularExpressions;
using Frameworks.AgentToolAbstractions;
using Microsoft.SemanticKernel;

namespace Frameworks.AgentToolImplement;

public class StringUtilsTool : IAgentTool
{
    public string Name => "string_utils";

    public string Description => "字符串处理工具。支持拼接、截取、替换、正则匹配等常用字符串操作。";

    public string InputDescription => "提供拼接、截取、替换、正则匹配等操作。";

    public Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        var operation = AgentToolValueReader.GetRequiredString(parameters, "operation");

        return operation.ToLowerInvariant() switch
        {
            "concat" => Concat(
                [.. AgentToolValueReader.GetStringList(parameters, "parts")],
                AgentToolValueReader.GetOptionalString(parameters, "separator"),
                cancellationToken),
            "substring" => Substring(
                AgentToolValueReader.GetRequiredString(parameters, "text"),
                AgentToolValueReader.GetOptionalInt(parameters, "start", 0),
                AgentToolValueReader.GetOptionalInt(parameters, "length", -1),
                cancellationToken),
            "replace" => Replace(
                AgentToolValueReader.GetRequiredString(parameters, "text"),
                AgentToolValueReader.GetRequiredString(parameters, "search"),
                AgentToolValueReader.GetOptionalString(parameters, "replacement"),
                cancellationToken),
            "regex" => RegexMatch(
                AgentToolValueReader.GetRequiredString(parameters, "text"),
                AgentToolValueReader.GetRequiredString(parameters, "pattern"),
                cancellationToken),
            _ => Task.FromResult(AgentToolExecutionResult.Fail($"Unknown operation '{operation}'. Supported: concat, substring, replace, regex"))
        };
    }

    [KernelFunction]
    [Description("将多个字符串片段使用指定分隔符拼接在一起。")]
    public Task<AgentToolExecutionResult> Concat(
        [Description("需要拼接的字符串片段列表")] string[] parts,
        [Description("分隔符，默认为空字符串")] string? separator,
        CancellationToken cancellationToken)
    {
        separator ??= "";
        var result = string.Join(separator, parts);
        return Task.FromResult(AgentToolExecutionResult.Ok(result, new { result, partsCount = parts.Length }));
    }

    [KernelFunction]
    [Description("从指定位置截取字符串的一部分。")]
    public Task<AgentToolExecutionResult> Substring(
        [Description("要截取的原始文本")] string text,
        [Description("起始位置（从0开始）")] int start,
        [Description("截取长度，默认为剩余全部，传入 -1 表示到末尾")] int length,
        CancellationToken cancellationToken)
    {
        if (start < 0 || start >= text.Length)
        {
            return Task.FromResult(AgentToolExecutionResult.Fail($"Start index {start} out of range for text of length {text.Length}."));
        }

        var actualLength = length >= 0
            ? Math.Min(length, text.Length - start)
            : text.Length - start;
        var result = text.Substring(start, actualLength);

        return Task.FromResult(AgentToolExecutionResult.Ok(result, new { result, start, actualLength }));
    }

    [KernelFunction]
    [Description("在字符串中查找并替换指定内容。")]
    public Task<AgentToolExecutionResult> Replace(
        [Description("原始文本")] string text,
        [Description("要搜索的字符串")] string search,
        [Description("替换为的内容，默认为空字符串")] string? replacement,
        CancellationToken cancellationToken)
    {
        replacement ??= "";
        var result = text.Replace(search, replacement);
        return Task.FromResult(AgentToolExecutionResult.Ok(result, new { result, occurrences = (text.Length - result.Length) / search.Length }));
    }

    [KernelFunction]
    [Description("使用正则表达式在文本中查找匹配。")]
    public Task<AgentToolExecutionResult> RegexMatch(
        [Description("要搜索的文本")] string text,
        [Description("正则表达式模式")] string pattern,
        CancellationToken cancellationToken)
    {
        var matches = Regex.Matches(text, pattern);
        var results = matches.Select(m => new
        {
            value = m.Value,
            index = m.Index,
            length = m.Length
        }).ToList();

        var content = results.Count > 0
            ? $"Found {results.Count} match(es):\n{string.Join("\n", results.Select(r => $"  [{r.index}] '{r.value}'"))}"
            : "No matches found.";

        return Task.FromResult(AgentToolExecutionResult.Ok(content, new { totalMatches = results.Count, matches = results }));
    }
}
