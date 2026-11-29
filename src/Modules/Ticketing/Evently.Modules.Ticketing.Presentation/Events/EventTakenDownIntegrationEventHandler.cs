using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Ticketing.Application.Events.TakeDownEvent;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Events;

internal sealed class EventTakenDownIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventTakenDownIntegrationEvent>
{
    public override async Task Handle(
        EventTakenDownIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new TakeDownEventCommand(integrationEvent.EventId, integrationEvent.PublicNotice),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(TakeDownEventCommand), result.Error);
        }
    }
}
