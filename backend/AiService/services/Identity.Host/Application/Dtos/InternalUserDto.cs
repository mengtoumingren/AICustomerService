namespace Identity.Host.Application.Dtos;

public class InternalUserDto
{
    public Guid Id { get; set; }
    public string Account { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
}