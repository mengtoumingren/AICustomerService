using System.ComponentModel.DataAnnotations;

namespace Agents.Host.Domain.Entities;

public class CustomTool
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; private set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; private set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string PackageFileName { get; private set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string EntryDllName { get; private set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string Version { get; private set; } = string.Empty;

    public bool IsEnabled { get; private set; }

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected CustomTool()
    {
    }

    public static CustomTool Create(string appId, string name, string description, string packageFileName, string entryDllName, string version)
    {
        if (string.IsNullOrWhiteSpace(appId))
            throw new InvalidOperationException("AppId is required.");

        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Tool name is required.");

        if (string.IsNullOrWhiteSpace(entryDllName))
            throw new InvalidOperationException("Entry DLL name is required.");

        if (string.IsNullOrWhiteSpace(version))
            throw new InvalidOperationException("Version is required.");

        return new CustomTool
        {
            AppId = appId.Trim(),
            Name = name.Trim(),
            Description = description?.Trim() ?? string.Empty,
            PackageFileName = packageFileName?.Trim() ?? string.Empty,
            EntryDllName = entryDllName.Trim(),
            Version = version.Trim(),
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    public void UpdateInfo(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Tool name is required.");

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void UpdatePackage(string packageFileName, string entryDllName, string version)
    {
        if (string.IsNullOrWhiteSpace(packageFileName))
            throw new InvalidOperationException("Package file name is required.");

        if (string.IsNullOrWhiteSpace(entryDllName))
            throw new InvalidOperationException("Entry DLL name is required.");

        if (string.IsNullOrWhiteSpace(version))
            throw new InvalidOperationException("Version is required.");

        PackageFileName = packageFileName.Trim();
        EntryDllName = entryDllName.Trim();
        Version = version.Trim();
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
