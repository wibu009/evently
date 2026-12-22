using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations;

internal sealed class OrganizationStatusChangedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<OrganizationStatusChangedDomainEvent>
{
    public override async Task Handle(OrganizationStatusChangedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        await eventBus.PublishAsync(
            new OrganizationStatusChangedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.OrganizationId,
                domainEvent.Status),
            cancellationToken);
}
