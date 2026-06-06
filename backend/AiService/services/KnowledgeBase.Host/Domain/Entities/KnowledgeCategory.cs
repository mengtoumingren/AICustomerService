using System.ComponentModel.DataAnnotations;

namespace KnowledgeBase.Host.Domain.Entities;

public class KnowledgeCategory
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string AppId { get; set; } = string.Empty;

    [Required]
    [MaxLength(32)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string HierarchyCode { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? ParentHierarchyCode { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<KnowledgeEntry> Entries { get; set; } = new List<KnowledgeEntry>();
}