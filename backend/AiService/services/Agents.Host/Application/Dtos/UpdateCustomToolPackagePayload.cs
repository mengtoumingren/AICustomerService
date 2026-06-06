namespace Agents.Host.Application.Dtos;

public class UpdateCustomToolPackagePayload
{
    public string EntryDllName { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
}
