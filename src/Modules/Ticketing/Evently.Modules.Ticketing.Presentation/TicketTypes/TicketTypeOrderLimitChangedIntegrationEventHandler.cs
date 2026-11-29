using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.TicketTypes;
using Evently.Modules.Ticketing.Application.TicketTypes.UpdateOrderLimit;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.TicketTypes;

internal sealed class TicketTypeOrderLimitChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<TicketTypeOrderLimitChangedIntegrationEvent>
{
    public override async Task Handle(TicketTypeOrderLimitChangedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(new UpdateTicketTypeOrderLimitCommand(integrationEvent.TicketTypeId, integrationEvent.MaxPerOrder), cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(UpdateTicketTypeOrderLimitCommand), result.Error);
        }
    }
}
