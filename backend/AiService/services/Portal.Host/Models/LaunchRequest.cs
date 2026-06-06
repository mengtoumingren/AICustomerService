namespace Portal.Host.Models;

public class LaunchRequest
{
    public string Account { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string AppId { get; set; } = string.Empty;

    /// <summary>
    /// Optional. If not provided, resolved from Applications service config by AppId.
    /// </summary>
    public string? CredentialCode { get; set; }

    /// <summary>
    /// Optional. If not provided, resolved from Applications service config by AppId.
    /// </summary>
    public string? ClientSecret { get; set; }

    /// <summary>
    /// Optional. If not provided, resolved from Applications service config by AppId.
    /// </summary>
    public string? ClientPageBaseUrl { get; set; }
}
