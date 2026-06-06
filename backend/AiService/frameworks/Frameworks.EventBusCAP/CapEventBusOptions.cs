namespace Frameworks.EventBusCAP;

public class CapEventBusOptions
{
    public string SubscriptionClientName { get; set; } = string.Empty;
    public int RetryCount { get; set; } = 10;
}
