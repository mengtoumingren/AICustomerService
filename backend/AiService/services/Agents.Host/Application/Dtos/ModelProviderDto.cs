namespace Agents.Host.Application.Dtos;

public class ModelProviderDto
{
    public Guid Id { get; init; }
    public string AppId { get; init; } = string.Empty;
    public string ProviderName { get; init; } = string.Empty;
    public string ProviderCode { get; init; } = string.Empty;
    public string ProviderType { get; init; } = string.Empty;
    public string ConfigContent { get; init; } = "{}";
    public bool IsEnabled { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
}

public class CreateModelProviderPayload
{
    public string AppId { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderType { get; set; } = string.Empty;
    public string ConfigContent { get; set; } = "{}";
}

public class UpdateModelProviderPayload
{
    public string ProviderName { get; set; } = string.Empty;
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderType { get; set; } = string.Empty;
    public string ConfigContent { get; set; } = "{}";
}

public class ChangeModelProviderStatusDto
{
    public bool Enable { get; set; }
}
