using Identity.Host.Application.Dtos;

namespace Identity.Host.Application
{
    public interface IUserConfigurationService
    {
        Task<UserConfigurationDto> GetUserConfigurationAsync(Guid userId);
        Task<string?> GetUserConfigurationValueAsync(Guid userId, string key);
        Task UpdateUserConfigurationAsync(Guid userId, UpdateUserConfigurationDto dto);
    }
}
