using Applications.Host.Application.Dtos;

namespace Applications.Host.Application;

public interface IPiiDetectionConfigurationService
{
    Task<PagedResultDto<PiiDetectionRuleDto>> GetRulesAsync(Guid ownerAccountId, Guid applicationId, int page = 1, int pageSize = 20);
    Task<PiiDetectionRuleDto?> GetRuleAsync(Guid ownerAccountId, Guid applicationId, Guid ruleId);
    Task<PiiDetectionRuleDto> CreateRuleAsync(Guid ownerAccountId, Guid applicationId, CreatePiiDetectionRuleDto dto);
    Task<PiiDetectionRuleDto?> UpdateRuleAsync(Guid ownerAccountId, Guid applicationId, Guid ruleId, UpdatePiiDetectionRuleDto dto);
    Task<bool> DeleteRuleAsync(Guid ownerAccountId, Guid applicationId, Guid ruleId);
    Task<bool> ChangeRuleStatusAsync(Guid ownerAccountId, Guid applicationId, Guid ruleId, bool enable);
    Task<List<PiiDetectionRuleSummaryDto>> GetEnabledRulesByAppIdAsync(string appId);
}
