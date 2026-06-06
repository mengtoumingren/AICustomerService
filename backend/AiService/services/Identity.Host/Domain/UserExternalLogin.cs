namespace Identity.Host.Domain;

public class UserExternalLogin
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Provider { get; private set; } = null!;
    public string ProviderUserId { get; private set; } = null!;
    public string? ProviderUsername { get; private set; }
    public DateTime LinkedAtUtc { get; private set; }

    public User User { get; private set; } = null!;

    protected UserExternalLogin() { }

    public UserExternalLogin(Guid userId, string provider, string providerUserId, string? providerUsername)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Provider = provider;
        ProviderUserId = providerUserId;
        ProviderUsername = providerUsername;
        LinkedAtUtc = DateTime.UtcNow;
    }
}
