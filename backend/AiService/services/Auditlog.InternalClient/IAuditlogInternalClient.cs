using Auditlog.InternalClient.Models;

namespace Auditlog.InternalClient;

public interface IAuditlogInternalClient
{
    Task<AuditLogEntryDto?> CreateAsync(CreateAuditLogDto dto, CancellationToken cancellationToken = default);
}
