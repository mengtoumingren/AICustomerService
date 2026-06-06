namespace Agents.Host.Application.Dtos;

public class CustomToolDto
{
    public Guid Id { get; init; }
    public string AppId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string PackageFileName { get; init; } = string.Empty;
    public string EntryDllName { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public bool IsEnabled { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
}
