using Applications.Host.Application.Dtos;
using Applications.Host.Domain.Entities;
using Applications.Host.Domain.Enums;
using Applications.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Applications.Host.Application;

public class PiiDetectionConfigurationService : IPiiDetectionConfigurationService
{
    private readonly ApplicationsDbContext _context;

    public PiiDetectionConfigurationService(ApplicationsDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultDto<PiiDetectionRuleDto>> GetRulesAsync(Guid ownerAccountId, Guid applicationId, int page = 1, int pageSize = 20)
    {
        await EnsureOwnerAsync(ownerAccountId, applicationId);

        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);

        var query = _context.PiiDetectionRules
            .Where(x => x.ApplicationId == applicationId);

        var totalCount = await query.CountAsync();

        var rules = await query
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultDto<PiiDetectionRuleDto>
        {
            TotalCount = totalCount,
            Items = rules.Select(MapToDto).ToArray()
        };
    }

    public async Task<PiiDetectionRuleDto?> GetRuleAsync(Guid ownerAccountId, Guid applicationId, Guid ruleId)
    {
        await EnsureOwnerAsync(ownerAccountId, applicationId);

        var rule = await _context.PiiDetectionRules
            .FirstOrDefaultAsync(x => x.Id == ruleId && x.ApplicationId == applicationId);

        return rule == null ? null : MapToDto(rule);
    }

    public async Task<PiiDetectionRuleDto> CreateRuleAsync(Guid ownerAccountId, Guid applicationId, CreatePiiDetectionRuleDto dto)
    {
        await EnsureOwnerAsync(ownerAccountId, applicationId);

        var rule = PiiDetectionRule.Create(
            applicationId,
            dto.Name,
            dto.SensitiveType,
            dto.DetectionMethod,
            dto.DetectionContent,
            dto.ProcessingMethod,
            dto.ReplacementText);

        _context.PiiDetectionRules.Add(rule);
        await _context.SaveChangesAsync();

        return MapToDto(rule);
    }

    public async Task<PiiDetectionRuleDto?> UpdateRuleAsync(Guid ownerAccountId, Guid applicationId, Guid ruleId, UpdatePiiDetectionRuleDto dto)
    {
        await EnsureOwnerAsync(ownerAccountId, applicationId);

        var rule = await _context.PiiDetectionRules
            .FirstOrDefaultAsync(x => x.Id == ruleId && x.ApplicationId == applicationId);

        if (rule == null) return null;

        rule.Update(
            dto.Name,
            dto.SensitiveType,
            dto.DetectionMethod,
            dto.DetectionContent,
            dto.ProcessingMethod,
            dto.ReplacementText);

        await _context.SaveChangesAsync();
        return MapToDto(rule);
    }

    public async Task<bool> DeleteRuleAsync(Guid ownerAccountId, Guid applicationId, Guid ruleId)
    {
        await EnsureOwnerAsync(ownerAccountId, applicationId);

        var rule = await _context.PiiDetectionRules
            .FirstOrDefaultAsync(x => x.Id == ruleId && x.ApplicationId == applicationId);

        if (rule == null) return false;

        _context.PiiDetectionRules.Remove(rule);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ChangeRuleStatusAsync(Guid ownerAccountId, Guid applicationId, Guid ruleId, bool enable)
    {
        await EnsureOwnerAsync(ownerAccountId, applicationId);

        var rule = await _context.PiiDetectionRules
            .FirstOrDefaultAsync(x => x.Id == ruleId && x.ApplicationId == applicationId);

        if (rule == null) return false;

        if (enable) rule.Enable();
        else rule.Disable();

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<PiiDetectionRuleSummaryDto>> GetEnabledRulesByAppIdAsync(string appId)
    {
        var application = await _context.Applications
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppId == appId);

        if (application == null) return new List<PiiDetectionRuleSummaryDto>();

        var rules = await _context.PiiDetectionRules
            .AsNoTracking()
            .Where(x => x.ApplicationId == application.Id && x.IsEnabled)
            .ToListAsync();

        return rules.Select(r => new PiiDetectionRuleSummaryDto
        {
            Id = r.Id,
            SensitiveType = r.SensitiveType,
            DetectionMethod = r.DetectionMethod,
            DetectionContent = r.DetectionContent,
            ProcessingMethod = r.ProcessingMethod,
            ReplacementText = r.ReplacementText
        }).ToList();
    }

    private async Task EnsureOwnerAsync(Guid ownerAccountId, Guid applicationId)
    {
        var isOwner = await _context.Applications
            .AnyAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId);

        if (!isOwner)
        {
            throw new InvalidOperationException("Only the application owner can manage PII detection rules.");
        }
    }

    private static PiiDetectionRuleDto MapToDto(PiiDetectionRule rule)
    {
        return new PiiDetectionRuleDto
        {
            Id = rule.Id,
            ApplicationId = rule.ApplicationId,
            Name = rule.Name,
            SensitiveType = rule.SensitiveType,
            DetectionMethod = rule.DetectionMethod,
            DetectionContent = rule.DetectionContent,
            ProcessingMethod = rule.ProcessingMethod,
            ReplacementText = rule.ReplacementText,
            IsEnabled = rule.IsEnabled,
            CreatedAtUtc = rule.CreatedAtUtc,
            UpdatedAtUtc = rule.UpdatedAtUtc
        };
    }
}
