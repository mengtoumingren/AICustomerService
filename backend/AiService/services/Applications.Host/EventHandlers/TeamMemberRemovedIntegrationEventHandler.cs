using Applications.Host.Application;
using Applications.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Applications.Host.EventHandlers;

public class TeamMemberRemovedIntegrationEventHandler : IIntegrationEventHandler<TeamMemberRemovedIntegrationEvent>
{
    private readonly IApplicationService _applicationService;

    public TeamMemberRemovedIntegrationEventHandler(IApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    public Task Handle(TeamMemberRemovedIntegrationEvent @event)
    {
        return _applicationService.DisableMembersByAccountIdAsync(@event.MemberAccountId);
    }
}