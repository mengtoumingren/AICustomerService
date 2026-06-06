namespace Conversation.Host.Application.Dtos;

public class PagedResultDto<T>
{
    public int TotalCount { get; set; }
    public IReadOnlyCollection<T> Items { get; set; } = Array.Empty<T>();
}