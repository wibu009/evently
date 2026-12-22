using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Organizations.Application.Events;
using MediatR;

namespace Evently.Modules.Organizations.Presentation.Events;

internal sealed class EventCanceledIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventCanceledIntegrationEvent>
{
    public override async Task Handle(
        EventCanceledIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result<Guid?> result = await sender.Send(
            new SyncOrganizationEventCommand(
                integrationEvent.EventId,
                OrganizationId: null,
                Status: 3,
                StartAtUtc: null,
                EndAtUtc: null,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(SyncOrganizationEventCommand), result.Error);
        }
    }
}
