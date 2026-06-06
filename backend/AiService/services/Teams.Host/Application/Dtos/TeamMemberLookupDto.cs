namespace Teams.Host.Application.Dtos;

public class TeamMemberLookupDto
{
    public Guid MemberAccountId { get; set; }
    public string MemberEmail { get; set; } = string.Empty;
}

public class TeamMemberLookupRequestDto
{
    public Guid OwnerAccountId { get; set; }
    public List<string> Emails { get; set; } = new();
}

public class PagedResultDto<T>
{
    public int TotalCount { get; set; }
    public IReadOnlyCollection<T> Items { get; set; } = Array.Empty<T>();
}