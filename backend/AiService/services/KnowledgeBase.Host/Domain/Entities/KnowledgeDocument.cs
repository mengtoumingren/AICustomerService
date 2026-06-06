using System.ComponentModel.DataAnnotations;

namespace KnowledgeBase.Host.Domain.Entities;

public class KnowledgeDocument
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Content { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string SourceType { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ExternalCode { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}