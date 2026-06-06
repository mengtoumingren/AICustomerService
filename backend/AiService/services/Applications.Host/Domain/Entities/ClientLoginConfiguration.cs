using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Applications.Host.Domain.Entities;

public class ClientLoginConfiguration
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ApplicationId { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public AiApplication? Application { get; set; }

    [Required]
    [MaxLength(100)]
    public string ClientCode { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ClientName { get; private set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string ClientSecret { get; private set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string AuthUrl { get; private set; } = string.Empty;

    [MaxLength(500)]
    public string ClientPageBaseUrl { get; private set; } = string.Empty;

    public List<string> AllowedFramingDomains { get; private set; } = new();

    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public void UpdateAllowedFramingDomains(List<string> domains)
    {
        AllowedFramingDomains = domains
            .Select(d => d.Trim().ToLowerInvariant())
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct()
            .ToList();
        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(string clientCode, string clientName, string clientSecret, string authUrl, string? clientPageBaseUrl = null)
    {
        if (string.IsNullOrWhiteSpace(clientCode) || string.IsNullOrWhiteSpace(clientName) || string.IsNullOrWhiteSpace(clientSecret) || string.IsNullOrWhiteSpace(authUrl))
        {
            throw new InvalidOperationException("Client login configuration is incomplete.");
        }

        ClientCode = clientCode.Trim();
        ClientName = clientName.Trim();
        ClientSecret = clientSecret.Trim();
        AuthUrl = authUrl.Trim();
        ClientPageBaseUrl = clientPageBaseUrl?.Trim() ?? string.Empty;
        UpdatedAt = DateTime.UtcNow;
    }
}