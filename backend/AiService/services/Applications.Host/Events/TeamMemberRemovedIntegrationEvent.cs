using Frameworks.EventBus.Events;

namespace Applications.Host.Events;

public record TeamMemberRemovedIntegrationEvent : IntegrationEvent
{
    public Guid MemberAccountId { get; init; }
}