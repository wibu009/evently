using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Payments.Application.Events.UpsertEventSaleWindow;
using MediatR;

namespace Evently.Modules.Payments.Presentation.Events;

internal sealed class EventPublishedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventPublishedIntegrationEvent>
{
    public override async Task Handle(EventPublishedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new UpsertEventSaleWindowCommand(
                integrationEvent.EventId,
                integrationEvent.OrganizationId,
                integrationEvent.StartAtUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(UpsertEventSaleWindowCommand), result.Error);
        }
    }
}
