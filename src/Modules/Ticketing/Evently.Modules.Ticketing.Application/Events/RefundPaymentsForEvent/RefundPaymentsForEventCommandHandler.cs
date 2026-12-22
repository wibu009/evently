using System.Data.Common;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.Application.Events.RefundPaymentsForEvent;

internal sealed class RefundPaymentsForEventCommandHandler(
    IEventRepository eventRepository,
    IOrderPaymentReplicaStore paymentReplicaStore,
    IOrderRepository orderRepository,
    IPaymentsServiceClient paymentsServiceClient,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RefundPaymentsForEventCommand>
{
    public async Task<Result> Handle(RefundPaymentsForEventCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        IReadOnlyList<OrderPaymentReplica> payments = await paymentReplicaStore.GetForEventAsync(@event.Id, cancellationToken);
        foreach (OrderPaymentReplica payment in payments)
        {
            if (payment.RefundableAmount <= decimal.Zero)
            {
                continue;
            }

            Result refundResult = await paymentsServiceClient.RefundOrderPaymentAsync(payment.OrderId, "Event canceled", cancellationToken);
            if (refundResult.IsFailure)
            {
                continue;
            }

            Order? order = await orderRepository.GetAsync(payment.OrderId, cancellationToken);
            if (order is not null && order.Status == OrderStatus.Paid)
            {
                _ = order.Refund();
            }
        }

        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        @event.PaymentsRefunded();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
