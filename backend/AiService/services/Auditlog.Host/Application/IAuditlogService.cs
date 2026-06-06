using Auditlog.Host.Application.Dtos;

namespace Auditlog.Host.Application;

public interface IAuditlogService
{
    Task<PagedResultDto<AuditLogEntryDto>> QueryAsync(AuditLogQueryDto query);
    Task<AuditLogEntryDto?> GetByIdAsync(Guid id);
    Task<AuditLogEntryDto> CreateAsync(CreateAuditLogDto dto);
}
