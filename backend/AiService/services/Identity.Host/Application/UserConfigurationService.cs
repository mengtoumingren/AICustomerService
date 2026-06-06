using Identity.Host.Application.Dtos;
using Identity.Host.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Identity.Host.Application
{
    public class UserConfigurationService : IUserConfigurationService
    {
        private readonly IdentityDbContext _dbContext;

        public UserConfigurationService(IdentityDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<UserConfigurationDto> GetUserConfigurationAsync(Guid userId)
        {
            var existing = await _dbContext.UserConfigurations
                .Where(x => x.UserId == userId)
                .ToListAsync();

            var existingKeys = existing.Select(x => x.Key).ToHashSet();

            // Create missing default config entries
            foreach (var def in UserConfigurationKeys.AllDefinitions)
            {
                if (!existingKeys.Contains(def.Key))
                {
                    var entry = new Domain.UserConfiguration(
                        userId, def.Key, def.DefaultValue,
                        def.Type, def.Service, def.Description);
                    _dbContext.UserConfigurations.Add(entry);
                    existing.Add(entry);
                }
            }

            await _dbContext.SaveChangesAsync();

            return new UserConfigurationDto
            {
                UserId = userId,
                Configurations = existing.Select(x => new ConfigurationEntryDto
                {
                    Key = x.Key,
                    Value = x.Value,
                    Type = x.Type,
                    Service = x.Service,
                    Description = x.Description,
                }).ToList()
            };
        }

        public async Task<string?> GetUserConfigurationValueAsync(Guid userId, string key)
        {
            var entry = await _dbContext.UserConfigurations
                .FirstOrDefaultAsync(x => x.UserId == userId && x.Key == key);

            if (entry != null)
                return entry.Value;

            var def = UserConfigurationKeys.AllDefinitions
                .FirstOrDefault(d => d.Key == key);
            return def?.DefaultValue;
        }

        public async Task UpdateUserConfigurationAsync(Guid userId, UpdateUserConfigurationDto dto)
        {
            foreach (var (key, value) in dto.Configurations)
            {
                var existing = await _dbContext.UserConfigurations
                    .FirstOrDefaultAsync(x => x.UserId == userId && x.Key == key);

                if (existing != null)
                {
                    existing.UpdateValue(value);
                }
                else
                {
                    var def = UserConfigurationKeys.AllDefinitions
                        .FirstOrDefault(d => d.Key == key);
                    if (def == null)
                        throw new Exception($"Unknown configuration key: {key}");

                    var entry = new Domain.UserConfiguration(
                        userId, key, value,
                        def.Type, def.Service, def.Description);
                    _dbContext.UserConfigurations.Add(entry);
                }
            }

            await _dbContext.SaveChangesAsync();
        }
    }
}
