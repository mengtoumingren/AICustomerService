using Auditlog.InternalClient.Models;
using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Auditlog.InternalClient;

public class AuditlogInternalClient : ServiceClientBase, IAuditlogInternalClient
{
    public const string OptionsName = "RemoteServices:AuditlogService";

    public AuditlogInternalClient(
        HttpClient httpClient,
        IOptionsMonitor<RemoteServiceOptions> options,
        ILogger<AuditlogInternalClient> logger)
        : base(httpClient, options.Get(OptionsName), logger)
    {
    }

    public Task<AuditLogEntryDto?> CreateAsync(CreateAuditLogDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<CreateAuditLogDto, AuditLogEntryDto>("api/internal/InternalAuditlog", dto);
    }
}
