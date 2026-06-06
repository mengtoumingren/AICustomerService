namespace Identity.Host.Domain
{
    public class UserConfiguration
    {
        public Guid UserId { get; private set; }
        public string Key { get; private set; } = null!;
        public string Value { get; private set; } = null!;
        public string Type { get; private set; } = null!;
        public string Service { get; private set; } = null!;
        public string Description { get; private set; } = null!;

        public User User { get; private set; } = null!;

        protected UserConfiguration() { } // For EF Core

        public UserConfiguration(Guid userId, string key, string value, string type, string service, string description)
        {
            UserId = userId;
            Key = key;
            Value = value;
            Type = type;
            Service = service;
            Description = description;
        }

        public void UpdateValue(string value)
        {
            Value = value;
        }
    }
}
