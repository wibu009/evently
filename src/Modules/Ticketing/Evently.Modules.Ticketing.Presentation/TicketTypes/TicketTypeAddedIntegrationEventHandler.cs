using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.TicketTypes;
using Evently.Modules.Ticketing.Application.TicketTypes.AddTicketType;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.TicketTypes;

internal sealed class TicketTypeAddedIntegrationEventHandler(ISender sender) : IntegrationEventHandler<TicketTypeAddedIntegrationEvent>
{
    public override async Task Handle(TicketTypeAddedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new AddTicketTypeCommand(
                integrationEvent.TicketType.Id,
                integrationEvent.TicketType.EventId,
                integrationEvent.TicketType.Name,
                integrationEvent.TicketType.Price,
                integrationEvent.TicketType.Currency,
                integrationEvent.TicketType.Quantity,
                integrationEvent.TicketType.MaxPerOrder),
            cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(AddTicketTypeCommand), result.Error);
        }
    }
}
