using Agents.Host.Application.Dtos;

namespace Agents.Host.Application;

public interface IModelProviderService
{
    Task<PagedResultDto<ModelProviderDto>> GetListAsync(string? appId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<ModelProviderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ModelProviderDto?> CreateAsync(CreateModelProviderPayload payload, CancellationToken cancellationToken = default);
    Task<ModelProviderDto?> UpdateAsync(Guid id, UpdateModelProviderPayload payload, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ChangeStatusAsync(Guid id, bool enable, CancellationToken cancellationToken = default);
    Task<ModelProviderDto?> GetEnabledProviderAsync(string appId, CancellationToken cancellationToken = default);
}
