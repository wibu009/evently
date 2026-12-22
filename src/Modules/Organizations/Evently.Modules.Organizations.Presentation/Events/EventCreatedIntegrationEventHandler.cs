using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Organizations.Application.Events;
using MediatR;

namespace Evently.Modules.Organizations.Presentation.Events;

internal sealed class EventCreatedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventCreatedIntegrationEvent>
{
    public override async Task Handle(
        EventCreatedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result<Guid?> result = await sender.Send(
            new SyncOrganizationEventCommand(
                integrationEvent.EventId,
                integrationEvent.OrganizationId,
                Status: 0,
                integrationEvent.StartAtUtc,
                integrationEvent.EndAtUtc,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(SyncOrganizationEventCommand), result.Error);
        }
    }
}
