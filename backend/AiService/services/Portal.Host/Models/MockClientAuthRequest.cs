namespace Portal.Host.Models;

public class MockClientAuthRequest
{
    public string AppId { get; set; } = string.Empty;
    public string CredentialCode { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
}