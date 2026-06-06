using System.Security.Cryptography;
using System.Text;
using KnowledgeBase.Host.Domain.Entities;

namespace KnowledgeBase.Host.Application;

public abstract class KnowledgeEntrySegmentBuilder
{
    public abstract string Name { get; }

    public abstract string Description { get; }

    public abstract List<KnowledgeEntrySegment> BuildSegments(IReadOnlyCollection<KnowledgeEntry> entries);

    protected static string CreatePointId(Guid entryId, int segmentIndex)
    {
        var rawValue = $"{entryId:N}:{segmentIndex}";
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawValue));
        var guidBytes = new byte[16];
        Array.Copy(hashBytes, guidBytes, guidBytes.Length);

        return new Guid(guidBytes).ToString();
    }
}
