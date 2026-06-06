namespace KnowledgeBase.Host.Application;

public class SegmentBuilderResolver : ISegmentBuilderResolver
{
    private readonly Dictionary<string, KnowledgeEntrySegmentBuilder> _builders;
    private readonly KnowledgeEntrySegmentBuilder _defaultBuilder;

    public SegmentBuilderResolver(IEnumerable<KnowledgeEntrySegmentBuilder> builders)
    {
        _builders = builders.ToDictionary(b => b.GetType().FullName!, StringComparer.OrdinalIgnoreCase);
        _defaultBuilder = _builders.Values.FirstOrDefault()
            ?? throw new InvalidOperationException("No KnowledgeEntrySegmentBuilder implementations registered.");
    }

    public KnowledgeEntrySegmentBuilder GetBuilder(string? builderType)
    {
        if (string.IsNullOrWhiteSpace(builderType))
        {
            return _defaultBuilder;
        }

        return _builders.TryGetValue(builderType, out var builder) ? builder : _defaultBuilder;
    }

    public IReadOnlyCollection<SegmentBuilderDescriptor> GetAllBuilders()
    {
        return _builders.Select(kv => new SegmentBuilderDescriptor
        {
            Type = kv.Key,
            Name = kv.Value.Name,
            Description = kv.Value.Description
        }).ToList();
    }
}
