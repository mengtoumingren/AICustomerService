using System.ComponentModel.DataAnnotations;

namespace Conversation.Host.Domain.Entities;

public class ConversationPlugin
{
    [Key]
    public Guid Id { get; private set; }

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; private set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; private set; }

    /// <summary>
    /// LLM 提示词，指导模型按插件约定的格式输出。
    /// </summary>
    public string? Prompt { get; private set; }

    /// <summary>
    /// IIFE 格式的 JavaScript 插件源码。
    /// </summary>
    [Required]
    public string SourceCode { get; private set; } = string.Empty;

    /// <summary>
    /// JSON 数组，如 ["external-link", "order-card"]。
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string MessageTypes { get; private set; } = "[]";

    public bool IsEnabled { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected ConversationPlugin()
    {
    }

    public static ConversationPlugin Create(
        string appId,
        string name,
        string? description,
        string? prompt,
        string sourceCode,
        string messageTypes)
    {
        if (string.IsNullOrWhiteSpace(appId))
            throw new InvalidOperationException("AppId is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Name is required.");
        if (string.IsNullOrWhiteSpace(sourceCode))
            throw new InvalidOperationException("SourceCode is required.");
        if (string.IsNullOrWhiteSpace(messageTypes))
            throw new InvalidOperationException("MessageTypes is required.");

        return new ConversationPlugin
        {
            Id = Guid.NewGuid(),
            AppId = appId.Trim(),
            Name = name.Trim(),
            Description = description?.Trim(),
            Prompt = prompt?.Trim(),
            SourceCode = sourceCode,
            MessageTypes = messageTypes,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
        };
    }

    public void Update(string name, string? description, string? prompt, string sourceCode, string messageTypes, bool isEnabled)
    {
        Name = name.Trim();
        Description = description?.Trim();
        Prompt = prompt?.Trim();
        SourceCode = sourceCode;
        MessageTypes = messageTypes;
        IsEnabled = isEnabled;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateStatus(bool isEnabled)
    {
        IsEnabled = isEnabled;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
