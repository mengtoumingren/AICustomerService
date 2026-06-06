using System.ComponentModel.DataAnnotations;

namespace Agents.Host.Domain.Entities;

public class AgentCallRecord
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    public int MonthlyCallCount { get; private set; }

    public int TotalCallCount { get; private set; }

    public int LimitCount { get; private set; }

    [Required]
    [MaxLength(7)]
    public string RecordMonth { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected AgentCallRecord()
    {
    }

    public static AgentCallRecord Create(string appId, int limitCount = 200)
    {
        if (string.IsNullOrWhiteSpace(appId))
            throw new InvalidOperationException("AppId is required.");

        var now = DateTime.UtcNow;
        return new AgentCallRecord
        {
            AppId = appId.Trim(),
            MonthlyCallCount = 0,
            TotalCallCount = 0,
            LimitCount = limitCount,
            RecordMonth = now.ToString("yyyy-MM"),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void UpdateLimitCount(int newLimit)
    {
        LimitCount = newLimit;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public bool TryIncrement()
    {
        var currentMonth = DateTime.UtcNow.ToString("yyyy-MM");
        if (RecordMonth != currentMonth)
        {
            MonthlyCallCount = 0;
            RecordMonth = currentMonth;
        }

        if (MonthlyCallCount >= LimitCount)
        {
            return false;
        }

        MonthlyCallCount++;
        TotalCallCount++;
        UpdatedAtUtc = DateTime.UtcNow;
        return true;
    }

    public void ResetIfMonthChanged()
    {
        var currentMonth = DateTime.UtcNow.ToString("yyyy-MM");
        if (RecordMonth != currentMonth)
        {
            MonthlyCallCount = 0;
            RecordMonth = currentMonth;
            UpdatedAtUtc = DateTime.UtcNow;
        }
    }
}
