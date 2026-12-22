using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Payments.Application.Events.MarkEventTakenDown;
using MediatR;

namespace Evently.Modules.Payments.Presentation.Events;

internal sealed class EventTakenDownIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventTakenDownIntegrationEvent>
{
    public override async Task Handle(EventTakenDownIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(new MarkEventTakenDownCommand(integrationEvent.EventId), cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(MarkEventTakenDownCommand), result.Error);
        }
    }
}
