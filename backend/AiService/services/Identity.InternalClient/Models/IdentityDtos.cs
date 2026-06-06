namespace Identity.InternalClient.Models;

public class InternalUserDto
{
    public Guid Id { get; set; }
    public string Account { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
}

public class ConfigurationEntryDto
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Service { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class UserConfigurationDto
{
    public Guid UserId { get; set; }
    public List<ConfigurationEntryDto> Configurations { get; set; } = new();
}

public class UpdateUserConfigurationDto
{
    public Dictionary<string, string> Configurations { get; set; } = new();
}
