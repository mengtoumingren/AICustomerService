namespace Identity.Host.Application.Dtos;

public class OAuthRedirectOptions
{
    public string FrontendRedirectUrl { get; set; } = "http://localhost:5173";

    /// <summary>
    /// Explicit GitHub OAuth callback URL. Must match the registered URL in GitHub OAuth App settings.
    /// If not set, it's dynamically constructed from the request host.
    /// </summary>
    public string? GitHubCallbackUrl { get; set; }
}
