namespace Conversation.Host.Application.Dtos;

public class ConversationPluginDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Prompt { get; set; }
    public string SourceCode { get; set; } = string.Empty;
    public string[] MessageTypes { get; set; } = [];
    public bool IsEnabled { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class ConversationPluginSummaryDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string[] MessageTypes { get; set; } = [];
    public bool IsEnabled { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class ConversationPluginSourceDto
{
    public Guid Id { get; set; }
    public string SourceCode { get; set; } = string.Empty;
}

public class CreateConversationPluginDto
{
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Prompt { get; set; }
    public string SourceCode { get; set; } = string.Empty;
    public string[] MessageTypes { get; set; } = [];
}

public class UpdateConversationPluginDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Prompt { get; set; }
    public string SourceCode { get; set; } = string.Empty;
    public string[] MessageTypes { get; set; } = [];
    public bool IsEnabled { get; set; }
}

public class UpdatePluginStatusDto
{
    public bool IsEnabled { get; set; }
}
