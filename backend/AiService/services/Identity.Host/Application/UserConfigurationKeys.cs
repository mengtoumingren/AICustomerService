namespace Identity.Host.Application
{
    public class ConfigKeyDefinition
    {
        public string Key { get; init; } = null!;
        public string Type { get; init; } = null!;
        public string DefaultValue { get; init; } = null!;
        public string Service { get; init; } = null!;
        public string Description { get; init; } = null!;
    }

    public static class UserConfigurationKeys
    {
        public const string Level = "identity.level";
        public const string MaxApplications = "applications.max-count";
        public const string MaxApplicationMembers = "applications.max-member-count";
        public const string MaxTeamMembers = "teams.max-member-count";
        public const string MaxKnowledgeBases = "knowledgebase.max-count";
        public const string MaxKnowledgeEntrySize = "knowledgebase.max-entry-size";
        public const string MaxCustomTools = "agents.max-custom-tools";
        public const string MaxSkills = "agents.max-skills";
        public const string DefaultMonthlyCallQuota = "agents.default-monthly-call-quota";
        public const string MaxMessagePlugins = "conversation.max-message-plugins";

        public static readonly List<ConfigKeyDefinition> AllDefinitions = new()
        {
            new() { Key = Level,                Type = "int", DefaultValue = "1",    Service = "identity",      Description = "用户等级" },
            new() { Key = MaxApplications,      Type = "int", DefaultValue = "3",    Service = "applications",  Description = "最大可创建应用数量" },
            new() { Key = MaxApplicationMembers,Type = "int", DefaultValue = "20",   Service = "applications",  Description = "每个应用最大成员数" },
            new() { Key = MaxTeamMembers,       Type = "int", DefaultValue = "20",   Service = "teams",         Description = "每个团队最大成员数" },
            new() { Key = MaxKnowledgeBases,    Type = "int", DefaultValue = "3",   Service = "knowledgebase", Description = "最大可创建知识库数量" },
            new() { Key = MaxKnowledgeEntrySize,Type = "int", DefaultValue = "5120", Service = "knowledgebase", Description = "单条知识内容最大字符数" },
            new() { Key = MaxCustomTools,       Type = "int", DefaultValue = "0",    Service = "agents",        Description = "可上传自定义工具数量(0=禁用)" },
            new() { Key = MaxSkills,            Type = "int", DefaultValue = "10",   Service = "agents",        Description = "可创建技能数量" },
            new() { Key = DefaultMonthlyCallQuota,Type="int",DefaultValue="200",     Service = "agents",        Description = "默认模型调用额度(次/月)" },
            new() { Key = MaxMessagePlugins,    Type = "int", DefaultValue = "10",   Service = "conversation",  Description = "消息插件管理数量" },
        };

        public static Dictionary<string, string> Defaults =>
            AllDefinitions.ToDictionary(d => d.Key, d => d.DefaultValue);
    }
}
