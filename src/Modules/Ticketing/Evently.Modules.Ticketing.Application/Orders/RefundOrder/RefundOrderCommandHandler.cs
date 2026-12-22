using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

namespace Evently.Modules.Ticketing.Application.Orders.RefundOrder;

internal sealed class RefundOrderCommandHandler(
    IOrderRepository orderRepository,
    IPaymentsServiceClient paymentsServiceClient,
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

        Result refunded = await paymentsServiceClient.RefundOrderPaymentAsync(order.Id, request.Reason, cancellationToken);
        if (refunded.IsFailure)
        {
            return refunded;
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

        if (!orderWasPaid)
        {
            await eventBus.PublishAsync(
                new OrderRefundedIntegrationEvent(Guid.CreateVersion7(), dateTimeProvider.UtcNow, order.Id),
                cancellationToken);
        }

        return Result.Success();
    }
}
