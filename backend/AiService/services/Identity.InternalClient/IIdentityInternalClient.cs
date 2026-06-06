using Identity.InternalClient.Models;

namespace Identity.InternalClient;

public interface IIdentityInternalClient
{
    Task<InternalUserDto?> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InternalUserDto?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<UserConfigurationDto?> GetUserConfigurationAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserConfigurationDto?> UpdateUserConfigurationAsync(Guid userId, Dictionary<string, string> configurations, CancellationToken cancellationToken = default);
    Task<string?> GetConfigValueAsync(Guid userId, string key, CancellationToken cancellationToken = default);
    Task<int> GetIntConfigAsync(Guid userId, string key, int defaultValue, CancellationToken cancellationToken = default);
}
