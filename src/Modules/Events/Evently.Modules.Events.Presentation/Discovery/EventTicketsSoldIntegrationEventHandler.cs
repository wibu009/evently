using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Discovery.RecordEventSales;
using Evently.Modules.Ticketing.IntegrationEvents.Events;
using MediatR;

namespace Evently.Modules.Events.Presentation.Discovery;

internal sealed class EventTicketsSoldIntegrationEventHandler(ISender sender) : IntegrationEventHandler<EventTicketsSoldIntegrationEvent>
{
    public override async Task Handle(EventTicketsSoldIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new RecordEventSalesCommand(integrationEvent.EventId, DateOnly.FromDateTime(integrationEvent.OccurredOnUtc), integrationEvent.Quantity),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(RecordEventSalesCommand), result.Error);
        }
    }
}
