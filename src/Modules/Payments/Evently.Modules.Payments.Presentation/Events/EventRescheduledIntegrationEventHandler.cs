using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Payments.Application.Events.RescheduleEventSaleWindow;
using MediatR;

namespace Evently.Modules.Payments.Presentation.Events;

internal sealed class EventRescheduledIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventRescheduledIntegrationEvent>
{
    public override async Task Handle(EventRescheduledIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new RescheduleEventSaleWindowCommand(integrationEvent.EventId, integrationEvent.StartAtUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(RescheduleEventSaleWindowCommand), result.Error);
        }
    }
}
