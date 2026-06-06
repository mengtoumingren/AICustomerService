using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Applications.Host.Application.Dtos;
using Applications.Host.Domain.Enums;
using Microsoft.Extensions.Logging;
using Agents.InternalClient;
using Agents.InternalClient.Models;

namespace Applications.Host.Application;

public class PiiDetectionService : IPiiDetectionService
{
    private readonly IPiiDetectionConfigurationService _piiConfigurationService;
    private readonly IAgentsInternalClient _agentsClient;
    private readonly ILogger<PiiDetectionService> _logger;

    public PiiDetectionService(
        IPiiDetectionConfigurationService piiConfigurationService,
        IAgentsInternalClient agentsClient,
        ILogger<PiiDetectionService> logger)
    {
        _piiConfigurationService = piiConfigurationService;
        _agentsClient = agentsClient;
        _logger = logger;
    }

    public async Task<PiiDetectResponseDto> DetectAsync(string appId, string messageContent, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(messageContent))
        {
            return new PiiDetectResponseDto
            {
                IsSensitive = false,
                ProcessedContent = messageContent,
                OriginalContent = messageContent
            };
        }

        var rules = await _piiConfigurationService.GetEnabledRulesByAppIdAsync(appId);
        if (rules == null || rules.Count == 0)
        {
            return new PiiDetectResponseDto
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

        var fastRules = rules.Where(r => r.DetectionMethod != PiiDetectionMethod.LLM).ToList();
        var llmRules = rules.Where(r => r.DetectionMethod == PiiDetectionMethod.LLM).ToList();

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

        return new PiiDetectResponseDto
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
            _logger.LogWarning(ex, "PII detection failed for rule {RuleId} with method {Method}.",
                rule.Id, rule.DetectionMethod);
            return (false, content);
        }
    }

    private (bool Matched, string? ProcessedContent) DetectByRegex(PiiDetectionRuleSummaryDto rule, string content)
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
                var processed = regex.Replace(content, replacement);
                return (true, processed);
            }

            return (true, content);
        }
        catch (RegexParseException)
        {
            _logger.LogWarning("Invalid regex pattern for PII rule {RuleId}: {Pattern}", rule.Id, rule.DetectionContent);
            return (false, content);
        }
    }

    private (bool Matched, string? ProcessedContent) DetectByKeyword(PiiDetectionRuleSummaryDto rule, string content)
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

        var response = await _agentsClient.InvokeAgentAsync(requestDto);
        if (response == null || string.IsNullOrWhiteSpace(response.Content))
        {
            return ([], [], content);
        }

        try
        {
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
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse LLM batch PII detection response.");
            return ([], [], content);
        }
    }
}
