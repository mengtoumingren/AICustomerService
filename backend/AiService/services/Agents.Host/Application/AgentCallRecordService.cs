using Agents.Host.Application.Dtos;
using Agents.Host.Domain.Entities;
using Agents.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Agents.Host.Application;

public class AgentCallRecordService : IAgentCallRecordService
{
    private readonly AgentsDbContext _dbContext;

    public AgentCallRecordService(AgentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AgentCallRecordDto?> GetUsageAsync(string appId, CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.AgentCallRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppId == appId, cancellationToken);

        if (record == null)
        {
            return null;
        }

        record.ResetIfMonthChanged();

        return new AgentCallRecordDto
        {
            AppId = record.AppId,
            MonthlyCallCount = record.MonthlyCallCount,
            TotalCallCount = record.TotalCallCount,
            LimitCount = record.LimitCount,
            RecordMonth = record.RecordMonth,
            NextResetDate = ComputeNextResetDate(record.RecordMonth)
        };
    }

    public async Task<AgentCallUsageDto> GetUsageForDisplayAsync(string appId, CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.AgentCallRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppId == appId, cancellationToken);

        if (record == null)
        {
            return new AgentCallUsageDto
            {
                MonthlyCallCount = 0,
                TotalCallCount = 0,
                LimitCount = 200,
                NextResetDate = ComputeNextResetDate(DateTime.UtcNow.ToString("yyyy-MM")),
                HasUsageRecord = false
            };
        }

        record.ResetIfMonthChanged();

        return new AgentCallUsageDto
        {
            MonthlyCallCount = record.MonthlyCallCount,
            TotalCallCount = record.TotalCallCount,
            LimitCount = record.LimitCount,
            NextResetDate = ComputeNextResetDate(record.RecordMonth),
            HasUsageRecord = true
        };
    }

    public async Task<bool> TryIncrementCallAsync(string appId, int? quotaOverride = null, CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.AgentCallRecords
            .FirstOrDefaultAsync(x => x.AppId == appId, cancellationToken);

        if (record == null)
        {
            record = AgentCallRecord.Create(appId, quotaOverride ?? 200);
            _dbContext.AgentCallRecords.Add(record);
        }
        else if (quotaOverride.HasValue && record.LimitCount != quotaOverride.Value)
        {
            record.UpdateLimitCount(quotaOverride.Value);
        }

        if (!record.TryIncrement())
        {
            return false;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static string ComputeNextResetDate(string recordMonth)
    {
        if (DateTime.TryParseExact(recordMonth, "yyyy-MM", null, System.Globalization.DateTimeStyles.None, out var parsed))
        {
            var nextMonth = parsed.AddMonths(1);
            return nextMonth.ToString("yyyy-MM-dd");
        }

        var fallbackNext = DateTime.UtcNow.AddMonths(1);
        return new DateTime(fallbackNext.Year, fallbackNext.Month, 1).ToString("yyyy-MM-dd");
    }
}
