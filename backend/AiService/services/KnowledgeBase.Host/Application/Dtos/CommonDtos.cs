namespace KnowledgeBase.Host.Application.Dtos;

public class PagedResultDto<T>
{
    public int TotalCount { get; set; }
    public IReadOnlyCollection<T> Items { get; set; } = Array.Empty<T>();
}

public class BatchOperationResultDto<T>
{
    public List<T> SuccessItems { get; set; } = new();
    public List<string> FailedKeys { get; set; } = new();
}