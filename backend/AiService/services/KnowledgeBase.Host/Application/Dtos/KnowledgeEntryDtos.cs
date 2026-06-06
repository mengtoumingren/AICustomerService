using KnowledgeBase.Host.Domain.Enums;

namespace KnowledgeBase.Host.Application.Dtos;

public class CreateKnowledgeEntryItemDto
{
    public string CategoryCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? SegmentBuilderType { get; set; }
}

public class BatchCreateKnowledgeEntriesDto
{
    public string AppId { get; set; } = string.Empty;
    public List<CreateKnowledgeEntryItemDto> Items { get; set; } = new();
}

public class UpdateKnowledgeEntryDto
{
    public string AppId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? SegmentBuilderType { get; set; }
}

public class ChangeKnowledgeEntryCategoryDto
{
    public string AppId { get; set; } = string.Empty;
    public string TargetCategoryCode { get; set; } = string.Empty;
    public List<Guid> EntryIds { get; set; } = new();
}

public class DeleteKnowledgeEntriesDto
{
    public string AppId { get; set; } = string.Empty;
    public List<Guid> EntryIds { get; set; } = new();
}

public class RebuildKnowledgeIndexDto
{
    public string AppId { get; set; } = string.Empty;
    public string? CategoryCode { get; set; }
    public List<Guid> EntryIds { get; set; } = new();
}

public class KnowledgeEntryDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public List<string> Tags { get; set; } = new();
    public IndexUpdateStatus IndexStatus { get; set; }
    public string? IndexErrorMessage { get; set; }
    public string? SegmentBuilderType { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class KnowledgeSearchRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public string? CategoryCode { get; set; }
    public string Query { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public int Top { get; set; } = 10;
}

public class KnowledgeSearchResultDto
{
    public Guid EntryId { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string CategoryCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public List<string> Tags { get; set; } = new();
    public string Snippet { get; set; } = string.Empty;
    public double Score { get; set; }
    public IndexUpdateStatus IndexStatus { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int StartLine { get; set; } = -1;
    public int EndLine { get; set; } = -1;
}