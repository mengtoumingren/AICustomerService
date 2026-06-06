namespace KnowledgeBase.Host.Application;

public interface ISegmentBuilderResolver
{
    KnowledgeEntrySegmentBuilder GetBuilder(string? builderType);

    IReadOnlyCollection<SegmentBuilderDescriptor> GetAllBuilders();
}
