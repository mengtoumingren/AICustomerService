using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Conversation.Host.Application.Dtos;
using Applications.InternalClient;
using Agents.InternalClient;
using Agents.InternalClient.Models;

namespace Conversation.Host.Application;

public class PiiDetectionService : IPiiDetectionService
{
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly IAgentsInternalClient _agentsClient;
    private readonly ILogger<PiiDetectionService> _logger;

    public PiiDetectionService(
        IApplicationsInternalClient applicationsClient,
        IAgentsInternalClient agentsClient,
        ILogger<PiiDetectionService> logger)
    {
        _applicationsClient = applicationsClient;
        _agentsClient = agentsClient;
        _logger = logger;
    }

    public async Task<PiiDetectionResult> DetectAsync(string appId, string messageContent, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(messageContent))
        {
            return new PiiDetectionResult
            {
                IsSensitive = false,
                ProcessedContent = messageContent,
                OriginalContent = messageContent
            };
        }

        List<PiiDetectionRuleSummaryDto>? rules;
        try
        {
            var rawRules = await _applicationsClient.GetEnabledPiiRulesAsync(appId);
            rules = rawRules?.Select(r => new PiiDetectionRuleSummaryDto
            {
                Id = r.Id,
                SensitiveType = r.SensitiveType,
                DetectionMethod = (PiiDetectionMethod)(int)r.DetectionMethod,
                DetectionContent = r.DetectionContent,
                ProcessingMethod = (PiiProcessingMethod)(int)r.ProcessingMethod,
                ReplacementText = r.ReplacementText
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取 PII 规则失败，跳过 PII 检测。AppId: {AppId}", appId);
            return new PiiDetectionResult
            {
                IsSensitive = false,
                ProcessedContent = messageContent,
                OriginalContent = messageContent
            };
        }

        if (rules == null || rules.Count == 0)
        {
            return new PiiDetectionResult
            {
                IsSensitive = false,
                ProcessedContent = messageContent,
                OriginalContent = messageContent
            };
        }

        var isSensitive = false;
        var hasDetectMode = false;
        var processedContent = messageContent;
        var matchedTypes = new List<string>();

        // Fast rules (Regex, Keyword)
        var fastRules = rules.Where(r => r.DetectionMethod != PiiDetectionMethod.LLM).ToList();
        foreach (var rule in fastRules)
        {
            var (matched, resultContent) = DetectByRule(rule, processedContent);

            if (matched)
            {
                isSensitive = true;
                matchedTypes.Add(rule.SensitiveType);

                if (rule.ProcessingMethod == PiiProcessingMethod.Detect)
                {
                    hasDetectMode = true;
                }
                else
                {
                    processedContent = resultContent ?? processedContent;
                }
            }
        }

        // LLM rules
        var llmRules = rules.Where(r => r.DetectionMethod == PiiDetectionMethod.LLM).ToList();
        if (llmRules.Count > 0)
        {
            var (batchMatchedTypes, batchMatchedRules, batchContent) =
                await DetectByLlmBatchAsync(appId, llmRules, processedContent, cancellationToken);

            if (batchMatchedTypes.Count > 0)
            {
                isSensitive = true;
                matchedTypes.AddRange(batchMatchedTypes);

                foreach (var matchedRule in batchMatchedRules)
                {
                    if (matchedRule.ProcessingMethod == PiiProcessingMethod.Detect)
                    {
                        hasDetectMode = true;
                    }
                }

                if (!hasDetectMode && batchContent != null)
                {
                    processedContent = batchContent;
                }
            }
        }

        return new PiiDetectionResult
        {
            IsSensitive = isSensitive,
            ProcessedContent = hasDetectMode ? null : processedContent,
            MatchedTypes = matchedTypes,
            OriginalContent = messageContent
        };
    }

    private (bool Matched, string? ProcessedContent) DetectByRule(PiiDetectionRuleSummaryDto rule, string content)
    {
        try
        {
            return rule.DetectionMethod switch
            {
                PiiDetectionMethod.Regex => DetectByRegex(rule, content),
                PiiDetectionMethod.Keyword => DetectByKeyword(rule, content),
                _ => (false, content)
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PII 规则检测异常。RuleId: {RuleId}, Method: {Method}", rule.Id, rule.DetectionMethod);
            return (false, content);
        }
    }

    private static (bool Matched, string? ProcessedContent) DetectByRegex(PiiDetectionRuleSummaryDto rule, string content)
    {
        try
        {
            var regex = new Regex(rule.DetectionContent, RegexOptions.IgnoreCase | RegexOptions.Compiled);
            if (!regex.IsMatch(content))
            {
                return (false, content);
            }

            if (rule.ProcessingMethod == PiiProcessingMethod.Desensitize)
            {
                var replacement = rule.ReplacementText ?? "***";
                return (true, regex.Replace(content, replacement));
            }

            return (true, content);
        }
        catch (RegexParseException)
        {
            return (false, content);
        }
    }

    private static (bool Matched, string? ProcessedContent) DetectByKeyword(PiiDetectionRuleSummaryDto rule, string content)
    {
        var keywords = rule.DetectionContent
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (keywords.Length == 0)
        {
            return (false, content);
        }

        var anyMatched = false;
        var processed = content;

        foreach (var keyword in keywords)
        {
            var index = processed.IndexOf(keyword, StringComparison.OrdinalIgnoreCase);
            if (index < 0) continue;

            anyMatched = true;

            if (rule.ProcessingMethod == PiiProcessingMethod.Desensitize)
            {
                var replacement = rule.ReplacementText ?? "***";
                processed = processed.Replace(keyword, replacement, StringComparison.OrdinalIgnoreCase);
            }
        }

        return (anyMatched, anyMatched ? processed : content);
    }

    private async Task<(List<string> MatchedTypes, List<PiiDetectionRuleSummaryDto> MatchedRules, string? ProcessedContent)> DetectByLlmBatchAsync(
        string appId,
        List<PiiDetectionRuleSummaryDto> rules,
        string content,
        CancellationToken cancellationToken)
    {
        var descriptionsBuilder = new StringBuilder();
        for (var i = 0; i < rules.Count; i++)
        {
            descriptionsBuilder.AppendLine($"{i + 1}. Type: \"{rules[i].SensitiveType}\" - {rules[i].DetectionContent}");
        }

        var llmPrompt = string.Format(
            "You are a PII detection assistant. Determine if the following message contains any sensitive information matching ANY of the following descriptions:\n{0}\nMessage to analyze:\n{1}\n\nRespond with ONLY a valid JSON object (no markdown, no explanation):\n{{\"isSensitive\": true/false, \"matchedTypes\": [\"type1\", \"type2\"], \"processedContent\": \"message with all sensitive content replaced\"}}",
            descriptionsBuilder.ToString(),
            content);

        var requestDto = new InvokeAgentRequestDto
        {
            AppId = appId,
            Input = llmPrompt,
            LoadSkills = false,
            DisableTools = true,
            MaxIterations = 1,
            Temperature = 0.1,
            History = new List<AgentConversationMessageDto>
            {
                new()
                {
                    Role = "system",
                    Content = "You are a PII detection assistant. Always respond with valid JSON only."
                }
            }
        };

        try
        {
            var response = await _agentsClient.InvokeAgentAsync(requestDto);
            if (response == null || string.IsNullOrWhiteSpace(response.Content))
            {
                return ([], [], content);
            }

            using var doc = JsonDocument.Parse(response.Content);
            var root = doc.RootElement;

            if (!root.TryGetProperty("isSensitive", out var sensitiveEl) || !sensitiveEl.GetBoolean())
            {
                return ([], [], content);
            }

            var matchedTypeNames = new List<string>();
            if (root.TryGetProperty("matchedTypes", out var typesEl))
            {
                foreach (var item in typesEl.EnumerateArray())
                {
                    var typeName = item.GetString();
                    if (!string.IsNullOrEmpty(typeName))
                    {
                        matchedTypeNames.Add(typeName);
                    }
                }
            }

            var matchedRules = rules
                .Where(r => matchedTypeNames.Contains(r.SensitiveType, StringComparer.OrdinalIgnoreCase))
                .ToList();

            string? processedContent = null;
            if (root.TryGetProperty("processedContent", out var processedEl))
            {
                processedContent = processedEl.GetString();
            }

            return (matchedTypeNames, matchedRules, processedContent ?? content);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LLM PII 批量检测异常");
            return ([], [], content);
        }
    }
}
