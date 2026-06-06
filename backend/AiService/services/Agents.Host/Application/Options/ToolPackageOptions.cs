namespace Agents.Host.Application.Options;

public class ToolPackageOptions
{
    public const string SectionName = "ToolPackage";

    public string StoragePath { get; set; } = "./ToolPackageStorage";

    public string LocalPath { get; set; } = "./ToolPackageLocal";
}
