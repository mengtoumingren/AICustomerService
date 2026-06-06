namespace Agents.Host.Application.Dtos;

public class AgentCallRecordDto
{
    public string AppId { get; init; } = string.Empty;
    public int MonthlyCallCount { get; init; }
    public int TotalCallCount { get; init; }
    public int LimitCount { get; init; }
    public string RecordMonth { get; init; } = string.Empty;
    public string NextResetDate { get; init; } = string.Empty;
}

public class AgentCallUsageDto
{
    public int MonthlyCallCount { get; init; }
    public int LimitCount { get; init; }
    public int TotalCallCount { get; init; }
    public string NextResetDate { get; init; } = string.Empty;
    public bool HasUsageRecord { get; init; }
}
