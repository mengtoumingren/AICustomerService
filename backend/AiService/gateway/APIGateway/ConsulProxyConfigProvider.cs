using Consul;
using Microsoft.Extensions.Primitives;
using Yarp.ReverseProxy.Configuration;
using YarpRouteConfig = Yarp.ReverseProxy.Configuration.RouteConfig;
using YarpClusterConfig = Yarp.ReverseProxy.Configuration.ClusterConfig;
using YarpDestinationConfig = Yarp.ReverseProxy.Configuration.DestinationConfig;

namespace APIGateway;

public class ConsulProxyConfigProvider : IProxyConfigProvider, IDisposable
{
    private readonly IConsulClient _consulClient;
    private readonly CancellationTokenSource _cts = new();
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(10);
    private readonly object _lock = new();
    private readonly ILogger<ConsulProxyConfigProvider>? _logger;

    private CancellationTokenSource _changeTokenSource = new();
    private volatile ProxyConfig _config;
    private Task _watchTask = Task.CompletedTask;

    public ConsulProxyConfigProvider(IConsulClient consulClient, ILogger<ConsulProxyConfigProvider>? logger = null)
    {
        _consulClient = consulClient;
        _logger = logger;
        _config = new ProxyConfig([], [], _changeTokenSource.Token);

        // 初始加载
        LoadConfigAsync().GetAwaiter().GetResult();

        // 后台轮询 Consul 变化
        _watchTask = PollChangesAsync(_cts.Token);
    }

    public IProxyConfig GetConfig() => _config;

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }

    private async Task PollChangesAsync(CancellationToken ct)
    {
        // 给其他服务一些启动时间
        await Task.Delay(3000, ct);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_pollInterval, ct);
                await LoadConfigAsync();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Consul 轮询异常");
            }
        }
    }

    private async Task LoadConfigAsync()
    {
        var response = await _consulClient.Agent.Services();
        if (response.Response == null) return;
        var services = response.Response.Values;

        // 按服务名称分组，同一服务的多个实例合并到同一个集群
        var serviceGroups = services.GroupBy(s => s.Service);

        var routes = new List<YarpRouteConfig>(serviceGroups.Count());
        var clusters = new List<YarpClusterConfig>(serviceGroups.Count());

        foreach (var group in serviceGroups)
        {
            var clusterId = $"consul/{group.Key}";
            var destinations = new Dictionary<string, YarpDestinationConfig>();
            var index = 0;
            foreach (var service in group)
            {
                var address = $"http://{service.Address}:{service.Port}";
                destinations[$"destination{index++}"] = new YarpDestinationConfig { Address = address };
            }

            clusters.Add(new YarpClusterConfig
            {
                ClusterId = clusterId,
                Destinations = destinations
            });

            routes.Add(new YarpRouteConfig
            {
                RouteId = $"{group.Key}-route",
                ClusterId = clusterId,
                Match = new RouteMatch { Path = $"{group.Key}/{{**catch-all}}" }
            });
        }

        var oldSource = _changeTokenSource;
        var newSource = new CancellationTokenSource();

        lock (_lock)
        {
            _changeTokenSource = newSource;
            _config = new ProxyConfig(routes, clusters, newSource.Token);
        }

        // 通知 YARP 重新加载配置
        try
        {
            oldSource.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // 忽略重复释放
        }
        oldSource.Dispose();

        _logger?.LogInformation("已加载 {RouteCount} 条路由", routes.Count);
    }

    private class ProxyConfig : IProxyConfig
    {
        public IReadOnlyList<YarpRouteConfig> Routes { get; }
        public IReadOnlyList<YarpClusterConfig> Clusters { get; }
        public IChangeToken ChangeToken { get; }

        public ProxyConfig(IReadOnlyList<YarpRouteConfig> routes, IReadOnlyList<YarpClusterConfig> clusters, CancellationToken cancellationToken)
        {
            Routes = routes;
            Clusters = clusters;
            ChangeToken = new CancellationChangeToken(cancellationToken);
        }
    }
}
