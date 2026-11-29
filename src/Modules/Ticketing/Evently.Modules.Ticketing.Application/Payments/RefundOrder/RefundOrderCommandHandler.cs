using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

namespace Evently.Modules.Ticketing.Application.Payments.RefundOrder;

/// <summary>
/// Refunds whatever is still refundable on an order's payment. Two situations reach here:
/// <list type="bullet">
/// <item>A paid order is canceled: the order becomes Refunded, which voids its tickets and
/// releases the stock (outbox), and the gateway refund is dispatched (outbox).</item>
/// <item>Money arrived after the order had already expired / been canceled: only the payment
/// is refunded — the stock was released long ago and must not be released twice.</item>
/// </list>
/// Safe to run more than once.
/// </summary>
internal sealed class RefundOrderCommandHandler(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    IDateTimeProvider dateTimeProvider,
    IEventBus eventBus,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RefundOrderCommand>
{
    public async Task<Result> Handle(RefundOrderCommand request, CancellationToken cancellationToken)
    {
        Order? order = await orderRepository.GetAsync(request.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(OrderErrors.NotFound(request.OrderId));
        }

        Payment? payment = await paymentRepository.GetForOrderAsync(order.Id, cancellationToken);
        if (payment is null)
        {
            return Result.Failure(PaymentErrors.NotFoundForOrder(order.Id));
        }

        if (payment.RefundableAmount > decimal.Zero)
        {
            Result refunded = payment.Refund(payment.RefundableAmount, dateTimeProvider.UtcNow);
            if (refunded.IsFailure)
            {
                return refunded;
            }
        }

        bool orderWasPaid = order.Status == OrderStatus.Paid;
        if (orderWasPaid)
        {
            Result orderRefunded = order.Refund();
            if (orderRefunded.IsFailure)
            {
                return orderRefunded;
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // A paid order announces itself through OrderRefundedDomainEvent. Anything else
        // (late payment on a closed order, or a retry after the order was already refunded)
        // reports completion directly so the saga can finish.
        if (!orderWasPaid)
        {
            await eventBus.PublishAsync(
                new OrderRefundedIntegrationEvent(Guid.CreateVersion7(), dateTimeProvider.UtcNow, order.Id),
                cancellationToken);
        }

        return Result.Success();
    }
}
