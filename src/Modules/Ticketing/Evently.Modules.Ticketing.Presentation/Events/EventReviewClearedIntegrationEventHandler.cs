using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Ticketing.Application.Events.ReleaseSales;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Events;

internal sealed class EventReviewClearedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventReviewClearedIntegrationEvent>
{
    public override async Task Handle(EventReviewClearedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(new ReleaseEventSalesCommand(integrationEvent.EventId), cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ReleaseEventSalesCommand), result.Error);
        }
    }
}
