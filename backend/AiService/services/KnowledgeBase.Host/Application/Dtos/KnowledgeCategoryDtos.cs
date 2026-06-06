namespace KnowledgeBase.Host.Application.Dtos;

public class CreateKnowledgeCategoryDto
{
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ParentCode { get; set; }
}

public class UpdateKnowledgeCategoryDto
{
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class KnowledgeCategoryDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string HierarchyCode { get; set; } = string.Empty;
    public string? ParentHierarchyCode { get; set; }
    public string? Description { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class KnowledgeCategoryTreeDto : KnowledgeCategoryDto
{
    public List<KnowledgeCategoryTreeDto> Children { get; set; } = new();
}