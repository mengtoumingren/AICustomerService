using System.ComponentModel.DataAnnotations;
using KnowledgeBase.Host.Domain.Enums;

namespace KnowledgeBase.Host.Domain.Entities;

public class KnowledgeEntry
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string AppId { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }

    [Required]
    [MaxLength(32)]
    public string CategoryCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Remark { get; set; }

    public IndexUpdateStatus IndexStatus { get; set; } = IndexUpdateStatus.Pending;

    [MaxLength(500)]
    public string? IndexErrorMessage { get; set; }

    [MaxLength(500)]
    public string? SegmentBuilderType { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public KnowledgeCategory? Category { get; set; }

    public ICollection<KnowledgeEntryTag> EntryTags { get; set; } = new List<KnowledgeEntryTag>();
}