using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Revenue.RecordRefund;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Payments.SyncReplicas;

public sealed record ApplyPaymentRefundedCommand(
    Guid PaymentId,
    Guid OrderId,
    Guid RefundId,
    decimal RefundAmount,
    decimal TotalAmountRefunded,
    bool IsFullyRefunded,
    DateTime RefundedAtUtc) : ICommand;

internal sealed class ApplyPaymentRefundedCommandHandler(
    IOrderPaymentReplicaStore replicaStore,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    ISender sender,
    IEventBus eventBus,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<ApplyPaymentRefundedCommand>
{
    public async Task<Result> Handle(ApplyPaymentRefundedCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.ApplyRefundAsync(
            request.PaymentId,
            request.OrderId,
            request.TotalAmountRefunded,
            request.IsFullyRefunded,
            request.RefundedAtUtc,
            cancellationToken);

        if (request.RefundId != Guid.Empty && request.RefundAmount > decimal.Zero)
        {
            Result ledgerResult = await sender.Send(
                new RecordRefundCommand(request.PaymentId, request.RefundId, request.RefundAmount, IsFinal: request.IsFullyRefunded),
                cancellationToken);

            if (ledgerResult.IsFailure)
            {
                return ledgerResult;
            }
        }

        if (request.IsFullyRefunded)
        {
            Order? order = await orderRepository.GetAsync(request.OrderId, cancellationToken);
            if (order is not null)
            {
                if (order.Status == OrderStatus.Paid)
                {
                    Result refunded = order.Refund();
                    if (refunded.IsFailure)
                    {
                        return refunded;
                    }

                    await unitOfWork.SaveChangesAsync(cancellationToken);
                }
                else if (order.Status is OrderStatus.Expired or OrderStatus.Canceled)
                {
                    await eventBus.PublishAsync(
                        new OrderRefundedIntegrationEvent(Guid.CreateVersion7(), dateTimeProvider.UtcNow, order.Id),
                        cancellationToken);
                }
            }
        }

        return Result.Success();
    }
}
