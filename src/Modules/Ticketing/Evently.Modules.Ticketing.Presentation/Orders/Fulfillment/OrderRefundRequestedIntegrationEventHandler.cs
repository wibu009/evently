using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Payments.RefundOrder;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Orders.Fulfillment;

/// <summary>Saga step: refund the captured payment and void the order's tickets.</summary>
internal sealed class OrderRefundRequestedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrderRefundRequestedIntegrationEvent>
{
    public override async Task Handle(
        OrderRefundRequestedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new RefundOrderCommand(integrationEvent.OrderId, integrationEvent.Reason),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(RefundOrderCommand), result.Error);
        }
    }
}
