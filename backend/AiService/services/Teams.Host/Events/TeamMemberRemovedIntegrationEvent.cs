using Frameworks.EventBus.Events;

namespace Teams.Host.Events;

public record TeamMemberRemovedIntegrationEvent : IntegrationEvent
{
    public Guid MemberAccountId { get; init; }
}