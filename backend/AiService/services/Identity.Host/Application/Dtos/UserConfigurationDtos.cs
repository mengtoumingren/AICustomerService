namespace Identity.Host.Application.Dtos
{
    public class ConfigurationEntryDto
    {
        public string Key { get; set; } = null!;
        public string Value { get; set; } = null!;
        public string Type { get; set; } = null!;
        public string Service { get; set; } = null!;
        public string Description { get; set; } = null!;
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
}
