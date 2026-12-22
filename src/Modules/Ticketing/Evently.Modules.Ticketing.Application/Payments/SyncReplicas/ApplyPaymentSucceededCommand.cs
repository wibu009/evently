using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

namespace Evently.Modules.Ticketing.Application.Payments.SyncReplicas;

public sealed record ApplyPaymentSucceededCommand(
    Guid PaymentId,
    Guid OrderId,
    string Provider,
    Guid? PaymentConnectionId,
    string TransactionReference,
    decimal Amount,
    decimal? PlatformFeeCollected,
    string Currency,
    DateTime PaidAtUtc) : ICommand;

internal sealed class ApplyPaymentSucceededCommandHandler(
    IOrderPaymentReplicaStore replicaStore,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IEventBus eventBus)
    : ICommandHandler<ApplyPaymentSucceededCommand>
{
    public async Task<Result> Handle(ApplyPaymentSucceededCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.MarkSucceededAsync(
            request.PaymentId,
            request.OrderId,
            request.Provider,
            request.PaymentConnectionId,
            request.TransactionReference,
            request.Amount,
            request.PlatformFeeCollected,
            request.Currency,
            request.PaidAtUtc,
            cancellationToken);

        Order? order = await orderRepository.GetAsync(request.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Success();
        }

        if (order.Status == OrderStatus.Pending)
        {
            Result paid = order.MarkAsPaid();
            if (paid.IsFailure)
            {
                return paid;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);

            await eventBus.PublishAsync(
                new OrderPaymentSucceededIntegrationEvent(
                    Guid.CreateVersion7(),
                    dateTimeProvider.UtcNow,
                    order.Id,
                    request.PaymentId,
                    arrivedAfterOrderClosed: false),
                cancellationToken);
        }
        else if (order.Status is OrderStatus.Expired or OrderStatus.Canceled)
        {
            await eventBus.PublishAsync(
                new OrderPaymentSucceededIntegrationEvent(
                    Guid.CreateVersion7(),
                    dateTimeProvider.UtcNow,
                    order.Id,
                    request.PaymentId,
                    arrivedAfterOrderClosed: true),
                cancellationToken);
        }

        return Result.Success();
    }
}
