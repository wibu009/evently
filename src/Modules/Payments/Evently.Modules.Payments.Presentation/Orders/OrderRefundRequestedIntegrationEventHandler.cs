using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Payments.RefundOrderPayment;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MediatR;

namespace Evently.Modules.Payments.Presentation.Orders;

internal sealed class OrderRefundRequestedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrderRefundRequestedIntegrationEvent>
{
    public override async Task Handle(OrderRefundRequestedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new RefundOrderPaymentCommand(integrationEvent.OrderId, integrationEvent.Reason),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(RefundOrderPaymentCommand), result.Error);
        }
    }
}
