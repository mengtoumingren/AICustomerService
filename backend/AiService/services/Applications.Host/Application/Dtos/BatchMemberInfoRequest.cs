namespace Applications.Host.Application.Dtos;

public class BatchMemberInfoRequest
{
    public string AppId { get; set; } = string.Empty;
    public List<Guid> AccountIds { get; set; } = new();
}
