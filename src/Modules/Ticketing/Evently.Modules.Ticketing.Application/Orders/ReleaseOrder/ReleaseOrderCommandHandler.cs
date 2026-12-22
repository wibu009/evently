using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;

internal sealed class ReleaseOrderCommandHandler(
    IOrderRepository orderRepository,
    IOrderPaymentReplicaStore paymentReplicaStore,
    IPaymentsServiceClient paymentsServiceClient,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ILogger<ReleaseOrderCommandHandler> logger)
    : ICommandHandler<ReleaseOrderCommand, ReleaseOutcome>
{
    public async Task<Result<ReleaseOutcome>> Handle(ReleaseOrderCommand request, CancellationToken cancellationToken)
    {
        Order? order = await orderRepository.GetAsync(request.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure<ReleaseOutcome>(OrderErrors.NotFound(request.OrderId));
        }

        switch (order.Status)
        {
            case OrderStatus.Expired or OrderStatus.Canceled:
                return ReleaseOutcome.AlreadyReleased;
            case OrderStatus.Paid or OrderStatus.Refunded:
                return ReleaseOutcome.NotApplicable;
        }

        Result<CancelPaymentOutcome> cancelResult = await paymentsServiceClient.CancelPaymentForOrderAsync(order.Id, cancellationToken);
        if (cancelResult.IsFailure)
        {
            return Result.Failure<ReleaseOutcome>(cancelResult.Error);
        }

        switch (cancelResult.Value)
        {
            case CancelPaymentOutcome.AlreadyPaid:
                logger.LogInformation(
                    "Order {OrderId} was paid while it was being released ({Kind}); recording the payment instead",
                    order.Id,
                    request.Kind);

                Result paid = order.MarkAsPaid();
                if (paid.IsFailure)
                {
                    return Result.Failure<ReleaseOutcome>(paid.Error);
                }

                await unitOfWork.SaveChangesAsync(cancellationToken);
                return ReleaseOutcome.PaidInstead;

            case CancelPaymentOutcome.StillProcessing:
                return Result.Failure<ReleaseOutcome>(PaymentErrors.StillProcessing);
        }

        Result closed = request.Kind == ReleaseKind.Expire
            ? order.Expire(request.Reason ?? OrderErrors.PaymentNotCompleted.Description)
            : order.Cancel(request.Reason);

        if (closed.IsFailure)
        {
            return Result.Failure<ReleaseOutcome>(closed.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        OrderPaymentReplica? replica = await paymentReplicaStore.GetForOrderAsync(order.Id, cancellationToken);
        if (replica is not null)
        {
            await paymentReplicaStore.MarkCanceledAsync(replica.Id, order.Id, dateTimeProvider.UtcNow, cancellationToken);
        }

        return ReleaseOutcome.Released;
    }
}
