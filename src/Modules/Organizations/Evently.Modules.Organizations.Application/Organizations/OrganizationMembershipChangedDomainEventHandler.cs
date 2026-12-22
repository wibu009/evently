using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations;

internal sealed class OrganizationMembershipChangedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<OrganizationMembershipChangedDomainEvent>
{
    public override async Task Handle(OrganizationMembershipChangedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        await eventBus.PublishAsync(
            new OrganizationMembershipChangedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.OrganizationId,
                domainEvent.UserId,
                domainEvent.Role,
                domainEvent.IsMember),
            cancellationToken);
}
