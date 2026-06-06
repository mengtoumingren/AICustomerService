namespace Frameworks.Redis;

public sealed class RedisInfrastructureOptions
{
    public const string SectionName = "Redis";

    public string ConnectionStringName { get; set; } = "redis";

    public string? Configuration { get; set; }

    public string? InstanceName { get; set; }
}