using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;
using Agents.Host.Application.Options;
using Agents.Host.Infrastructure.Data;
using Agents.InternalClient;
using Frameworks.AgentToolAbstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SharpCompress.Readers;

namespace Agents.Host.Application.Tools;

public class ToolHostService : IToolHostService, IDisposable
{
    private readonly string _localPath;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IAgentsInternalClient _agentsClient;
    private readonly ConcurrentDictionary<Guid, LoadedToolInfo> _loadedTools = new();
    private readonly object _lock = new();

    public ToolHostService(IOptions<ToolPackageOptions> options, IServiceScopeFactory scopeFactory, IAgentsInternalClient agentsClient)
    {
        _localPath = Path.GetFullPath(options.Value.LocalPath);
        _scopeFactory = scopeFactory;
        _agentsClient = agentsClient;
    }

    public IReadOnlyDictionary<string, IReadOnlyList<IAgentTool>> GetToolsGroupedByAppId()
    {
        return _loadedTools.Values
            .Select(x => (x.AppId, x.ToolInstances))
            .ToDictionary(x => x.AppId, x => (IReadOnlyList<IAgentTool>)x.ToolInstances);
    }

    public IReadOnlyCollection<IAgentTool> GetLoadedTools()
    {
        return _loadedTools.Values
            .SelectMany(x => x.ToolInstances)
            .ToArray();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();

        var enabledToolIds = await dbContext.CustomTools
            .AsNoTracking()
            .Where(x => x.IsEnabled)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        foreach (var toolId in enabledToolIds)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                await LoadToolAsync(toolId, cancellationToken);
            }
            catch
            {
                // Log but don't fail startup for individual tool load failures
            }
        }
    }

    public async Task LoadToolAsync(Guid toolId, CancellationToken cancellationToken)
    {
        // Look up tool info from DB
        string appId, version, entryDllName, packageFileName;

        using (var scope = _scopeFactory.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
            var entity = await dbContext.CustomTools.FindAsync([toolId], cancellationToken);
            if (entity == null || !entity.IsEnabled)
                return;

            appId = entity.AppId;
            version = entity.Version;
            entryDllName = entity.EntryDllName;
            packageFileName = entity.PackageFileName;
        }

        // Download rar from remote server
        var localToolDir = Path.Combine(_localPath, toolId.ToString(), version);
        var localRarPath = Path.Combine(localToolDir, packageFileName);

        var packageBytes = await _agentsClient.DownloadPackageAsync(toolId, cancellationToken);
        if (packageBytes == null || packageBytes.Length == 0)
            return;

        Directory.CreateDirectory(localToolDir);
        await File.WriteAllBytesAsync(localRarPath, packageBytes, cancellationToken);

        // Extract rar
        ExtractRar(localRarPath, localToolDir);

        // Load assembly
        var dllPath = Path.Combine(localToolDir, entryDllName);
        if (!File.Exists(dllPath))
            return;

        var loadContext = new CustomAssemblyLoadContext(toolId.ToString());
        var assembly = loadContext.LoadFromAssemblyPath(dllPath);

        // Discover IAgentTool implementations
        var toolInstances = new List<IAgentTool>();
        foreach (var type in assembly.GetExportedTypes())
        {
            if (typeof(IAgentTool).IsAssignableFrom(type) && !type.IsAbstract && type.IsClass)
            {
                if (Activator.CreateInstance(type) is IAgentTool instance)
                {
                    toolInstances.Add(instance);
                }
            }
        }

        lock (_lock)
        {
            // Unload existing if any
            if (_loadedTools.TryRemove(toolId, out var existing))
            {
                existing.Dispose();
            }

            _loadedTools[toolId] = new LoadedToolInfo(appId, loadContext, toolInstances);
        }
    }

    public Task UnloadToolAsync(Guid toolId)
    {
        lock (_lock)
        {
            if (_loadedTools.TryRemove(toolId, out var existing))
            {
                existing.Dispose();
            }
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        foreach (var info in _loadedTools.Values)
        {
            info.Dispose();
        }
        _loadedTools.Clear();
    }

    private static void ExtractRar(string rarPath, string targetDir)
    {
        using var stream = File.OpenRead(rarPath);
        using var reader = ReaderFactory.Open(stream);
        while (reader.MoveToNextEntry())
        {
            if (!reader.Entry.IsDirectory)
            {
                reader.WriteEntryToDirectory(targetDir, new SharpCompress.Common.ExtractionOptions
                {
                    ExtractFullPath = true,
                    Overwrite = true
                });
            }
        }
    }

    private sealed class CustomAssemblyLoadContext(string name) : AssemblyLoadContext(name, isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            return null;
        }
    }

    private sealed class LoadedToolInfo : IDisposable
    {
        public string AppId { get; }
        public CustomAssemblyLoadContext LoadContext { get; }
        public IReadOnlyList<IAgentTool> ToolInstances { get; }

        public LoadedToolInfo(string appId, CustomAssemblyLoadContext loadContext, List<IAgentTool> toolInstances)
        {
            AppId = appId;
            LoadContext = loadContext;
            ToolInstances = toolInstances;
        }

        public void Dispose()
        {
            LoadContext.Unload();
        }
    }
}
