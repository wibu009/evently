using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Payments.Application.Events.MarkEventCanceled;
using MediatR;

namespace Evently.Modules.Payments.Presentation.Events;

internal sealed class EventCanceledIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventCanceledIntegrationEvent>
{
    public override async Task Handle(EventCanceledIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(new MarkEventCanceledCommand(integrationEvent.EventId), cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(MarkEventCanceledCommand), result.Error);
        }
    }
}
