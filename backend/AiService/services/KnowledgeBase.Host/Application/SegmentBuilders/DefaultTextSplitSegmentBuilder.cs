using System.Text;
using KnowledgeBase.Host.Domain.Entities;
using Microsoft.Extensions.Options;

namespace KnowledgeBase.Host.Application.SegmentBuilders;

public class DefaultTextSplitSegmentBuilder : KnowledgeEntrySegmentBuilder
{
    private readonly KnowledgeIndexingOptions _options;

    public DefaultTextSplitSegmentBuilder(IOptions<KnowledgeIndexingOptions> options)
    {
        _options = options.Value;
    }

    public override string Name => "文本拆分";

    public override string Description => "按段落和字符数拆分文本内容（默认）";

    public override List<KnowledgeEntrySegment> BuildSegments(IReadOnlyCollection<KnowledgeEntry> entries)
    {
        var segments = new List<KnowledgeEntrySegment>();
        foreach (var entry in entries)
        {
            var tags = entry.EntryTags.Select(x => x.Value).ToList();
            var tagText = tags.Count == 0 ? string.Empty : $"\n标签：{string.Join('、', tags)}";
            var remarkText = string.IsNullOrWhiteSpace(entry.Remark) ? string.Empty : $"\n备注：{entry.Remark}";
            var fullText = $"标题：{entry.Title}{remarkText}{tagText}\n内容：{entry.Content}";

            // Normalize once for consistent character position tracking
            fullText = fullText.Replace("\r\n", "\n");
            var contentMarker = "\n内容：";
            var contentStart = fullText.IndexOf(contentMarker, StringComparison.Ordinal) + contentMarker.Length;

            foreach (var (result, segmentIndex) in SplitText(fullText).Select((value, index) => (value, index)))
            {
                segments.Add(new KnowledgeEntrySegment
                {
                    PointId = CreatePointId(entry.Id, segmentIndex),
                    EntryId = entry.Id,
                    AppId = entry.AppId,
                    CategoryCode = entry.CategoryCode,
                    Title = entry.Title,
                    Remark = entry.Remark,
                    Tags = tags,
                    UpdatedAt = entry.UpdatedAt,
                    Snippet = result.Text,
                    EmbeddingText = result.Text,
                    StartLine = CountNewlines(fullText, contentStart, result.CharStart),
                    EndLine = CountNewlines(fullText, contentStart, result.CharEnd)
                });
            }
        }

        return segments;
    }

    private IEnumerable<(string Text, int CharStart, int CharEnd)> SplitText(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            yield break;
        }

        var chunkSize = Math.Max(_options.ChunkSize, 200);
        var overlap = Math.Clamp(_options.ChunkOverlap, 0, chunkSize / 2);
        var mergeThreshold = chunkSize >> 1;

        var text = content.Replace("\r\n", "\n");
        var buffer = new StringBuilder(chunkSize);
        var bufferCharStart = 0;
        var bufferCharEnd = 0;
        var pos = 0;

        while (pos < text.Length)
        {
            while (pos < text.Length && text[pos] == '\n')
            {
                pos++;
            }

            if (pos >= text.Length)
            {
                break;
            }

            var nextBreak = text.IndexOf("\n\n", pos, StringComparison.Ordinal);
            int rawStart = pos;
            int rawEnd;

            if (nextBreak < 0)
            {
                rawEnd = text.Length;
                pos = text.Length;
            }
            else
            {
                rawEnd = nextBreak;
                pos = nextBreak + 2;
            }

            var rawParagraph = text.Substring(rawStart, rawEnd - rawStart);
            var paragraph = rawParagraph.Trim();

            if (paragraph.Length == 0)
            {
                continue;
            }

            // Find the trimmed paragraph's exact character range in the original text
            var paraTrimmedStart = rawStart + rawParagraph.IndexOf(paragraph, StringComparison.Ordinal);
            var paraTrimmedEnd = paraTrimmedStart + paragraph.Length;

            if (paragraph.Length <= mergeThreshold)
            {
                if (buffer.Length == 0)
                {
                    bufferCharStart = paraTrimmedStart;
                }

                if (buffer.Length > 0 && buffer.Length + paragraph.Length + 1 > mergeThreshold)
                {
                    yield return (buffer.ToString(), bufferCharStart, bufferCharEnd);
                    buffer.Clear();
                    bufferCharStart = paraTrimmedStart;
                }

                if (buffer.Length > 0)
                {
                    buffer.Append('\n');
                }

                buffer.Append(paragraph);
                bufferCharEnd = paraTrimmedEnd;
                continue;
            }

            if (buffer.Length > 0)
            {
                yield return (buffer.ToString(), bufferCharStart, bufferCharEnd);
                buffer.Clear();
            }

            if (paragraph.Length <= chunkSize)
            {
                yield return (paragraph, paraTrimmedStart, paraTrimmedEnd);
            }
            else
            {
                var start = 0;
                while (start < paragraph.Length)
                {
                    var length = Math.Min(chunkSize, paragraph.Length - start);
                    var chunkStart = paraTrimmedStart + start;
                    var chunkEnd = chunkStart + length;
                    yield return (paragraph.Substring(start, length), chunkStart, chunkEnd);

                    if (start + length >= paragraph.Length)
                    {
                        break;
                    }

                    start += Math.Max(1, length - overlap);
                }
            }
        }

        if (buffer.Length > 0)
        {
            yield return (buffer.ToString(), bufferCharStart, bufferCharEnd);
        }
    }

    private static int CountNewlines(string text, int from, int to)
    {
        if (from >= to || from >= text.Length)
        {
            return 0;
        }

        to = Math.Min(to, text.Length);
        var count = 0;
        for (var i = from; i < to; i++)
        {
            if (text[i] == '\n')
            {
                count++;
            }
        }

        return count;
    }
}
