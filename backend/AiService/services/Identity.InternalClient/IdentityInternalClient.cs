using System.Net.Http.Json;
using Identity.InternalClient.Models;
using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.InternalClient;

public class IdentityInternalClient : ServiceClientBase, IIdentityInternalClient
{
    public const string OptionsName = "RemoteServices:IdentityService";

    public IdentityInternalClient(
        HttpClient httpClient,
        IOptionsMonitor<RemoteServiceOptions> options,
        ILogger<IdentityInternalClient> logger)
        : base(httpClient, options.Get(OptionsName), logger)
    {
    }

    public Task<InternalUserDto?> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return GetAsync<InternalUserDto>("api/internal/InternalUser/by-id", new() { ["id"] = id.ToString() });
    }

    public Task<InternalUserDto?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return GetAsync<InternalUserDto>("api/internal/InternalUser/by-email", new() { ["email"] = email });
    }

    public Task<UserConfigurationDto?> GetUserConfigurationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return GetAsync<UserConfigurationDto>("api/internal/InternalUserConfiguration/by-user", new() { ["userId"] = userId.ToString() });
    }

    public async Task<UserConfigurationDto?> UpdateUserConfigurationAsync(Guid userId, Dictionary<string, string> configurations, CancellationToken cancellationToken = default)
    {
        var dto = new UpdateUserConfigurationDto { Configurations = configurations };
        using var request = CreateRequest(HttpMethod.Put, $"api/internal/InternalUserConfiguration/by-user?userId={userId}");
        request.Content = System.Net.Http.Json.JsonContent.Create(dto);
        using var response = await HttpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;
        return await response.Content.ReadFromJsonAsync<UserConfigurationDto>(cancellationToken: cancellationToken);
    }

    public async Task<string?> GetConfigValueAsync(Guid userId, string key, CancellationToken cancellationToken = default)
    {
        var config = await GetUserConfigurationAsync(userId, cancellationToken);
        return config?.Configurations.FirstOrDefault(c => c.Key == key)?.Value;
    }

    public async Task<int> GetIntConfigAsync(Guid userId, string key, int defaultValue, CancellationToken cancellationToken = default)
    {
        var value = await GetConfigValueAsync(userId, key, cancellationToken);
        if (value == null || !int.TryParse(value, out var result))
            return defaultValue;
        return result;
    }
}
