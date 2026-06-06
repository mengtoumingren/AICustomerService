using System.ComponentModel.DataAnnotations;

namespace Agents.Host.Domain.Entities;

public class ModelProvider
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ProviderName { get; private set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string ProviderCode { get; private set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string ProviderType { get; private set; } = string.Empty;

    [Required]
    public string ConfigContent { get; private set; } = "{}";

    public bool IsEnabled { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected ModelProvider()
    {
    }

    public static ModelProvider Create(string appId, string providerName, string providerCode, string providerType, string configContent)
    {
        if (string.IsNullOrWhiteSpace(appId))
            throw new InvalidOperationException("AppId is required.");
        if (string.IsNullOrWhiteSpace(providerName))
            throw new InvalidOperationException("Provider name is required.");
        if (string.IsNullOrWhiteSpace(providerCode))
            throw new InvalidOperationException("Provider code is required.");
        if (string.IsNullOrWhiteSpace(providerType))
            throw new InvalidOperationException("Provider type is required.");
        if (string.IsNullOrWhiteSpace(configContent))
            throw new InvalidOperationException("Config content is required.");

        var validTypes = new[] { "OpenAICompatible", "Ollama" };
        if (!validTypes.Contains(providerType, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Provider type must be one of: {string.Join(", ", validTypes)}");

        return new ModelProvider
        {
            AppId = appId.Trim(),
            ProviderName = providerName.Trim(),
            ProviderCode = providerCode.Trim(),
            ProviderType = providerType,
            ConfigContent = configContent,
            IsEnabled = false,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    public void UpdateInfo(string providerName, string providerCode, string providerType, string configContent)
    {
        if (string.IsNullOrWhiteSpace(providerName))
            throw new InvalidOperationException("Provider name is required.");
        if (string.IsNullOrWhiteSpace(providerCode))
            throw new InvalidOperationException("Provider code is required.");
        if (string.IsNullOrWhiteSpace(providerType))
            throw new InvalidOperationException("Provider type is required.");
        if (string.IsNullOrWhiteSpace(configContent))
            throw new InvalidOperationException("Config content is required.");

        var validTypes = new[] { "OpenAICompatible", "Ollama" };
        if (!validTypes.Contains(providerType, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Provider type must be one of: {string.Join(", ", validTypes)}");

        ProviderName = providerName.Trim();
        ProviderCode = providerCode.Trim();
        ProviderType = providerType;
        ConfigContent = configContent;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Enable()
    {
        IsEnabled = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Disable()
    {
        IsEnabled = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
