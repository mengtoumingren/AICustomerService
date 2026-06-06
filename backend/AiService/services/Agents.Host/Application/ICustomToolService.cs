using Agents.Host.Application.Dtos;

namespace Agents.Host.Application;

public interface ICustomToolService
{
    Task<PagedResultDto<CustomToolDto>> GetListAsync(string? appId, int page, int pageSize, CancellationToken cancellationToken);
    Task<CustomToolDto?> CreateAsync(CreateCustomToolPayload payload, byte[] packageFile, string packageFileName, CancellationToken cancellationToken);
    Task<CustomToolDto?> UpdateInfoAsync(Guid id, UpdateCustomToolInfoPayload payload, CancellationToken cancellationToken);
    Task<CustomToolDto?> UpdatePackageAsync(Guid id, UpdateCustomToolPackagePayload payload, byte[] packageFile, string packageFileName, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ChangeStatusAsync(Guid id, bool enable, CancellationToken cancellationToken);
}
