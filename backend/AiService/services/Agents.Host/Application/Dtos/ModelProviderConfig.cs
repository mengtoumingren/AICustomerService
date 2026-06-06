using System.Text.Json.Serialization;

namespace Agents.Host.Application.Dtos;

public class ModelProviderConfig
{
    [JsonPropertyName("Provider")]
    public string Provider { get; set; } = "OpenAICompatible";

    [JsonPropertyName("Model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("BaseUrl")]
    public string BaseUrl { get; set; } = string.Empty;

    [JsonPropertyName("ApiKey")]
    public string? ApiKey { get; set; }

    [JsonPropertyName("OrganizationId")]
    public string? OrganizationId { get; set; }

    [JsonPropertyName("ServiceId")]
    public string? ServiceId { get; set; } = "agent-chat";

    [JsonPropertyName("MaxIterations")]
    public int MaxIterations { get; set; } = 8;

    [JsonPropertyName("DisableThinkingMode")]
    public bool DisableThinkingMode { get; set; } = true;

    [JsonPropertyName("SystemPrompt")]
    public string SystemPrompt { get; set; } = "You are the platform agent for an AI customer service system. Follow the active skills, use tools only when needed, and return concise, grounded answers.";
}
