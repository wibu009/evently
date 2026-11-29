using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Tickets.CreateTicketBatch;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Orders.Fulfillment;

/// <summary>Saga step: issue the tickets of a paid order.</summary>
internal sealed class OrderTicketIssuanceRequestedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrderTicketIssuanceRequestedIntegrationEvent>
{
    public override async Task Handle(
        OrderTicketIssuanceRequestedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(new CreateTicketBatchCommand(integrationEvent.OrderId), cancellationToken);

        // Refunded before tickets went out: there is nothing to issue, the saga is already refunding.
        if (result.IsFailure && result.Error != OrderErrors.NotPaid)
        {
            throw new EventlyException(nameof(CreateTicketBatchCommand), result.Error);
        }
    }
}
