namespace Portal.Host.Models;

public class CustomerPortalAuthTicket
{
    public string AppId { get; set; } = string.Empty;
    public string CredentialCode { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
}