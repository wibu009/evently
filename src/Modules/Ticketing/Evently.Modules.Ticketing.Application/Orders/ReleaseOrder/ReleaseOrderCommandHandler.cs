using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;

internal sealed class ReleaseOrderCommandHandler(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    IPaymentGatewayResolver gatewayResolver,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ISender sender,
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

        Payment? payment = await paymentRepository.GetForOrderAsync(order.Id, cancellationToken);

        if (payment is { Status: PaymentStatus.Pending, TransactionReference: not null })
        {
            ResolvedPaymentGateway? resolved = await gatewayResolver.ResolveForPaymentAsync(
                payment.PaymentConnectionId,
                payment.Provider,
                cancellationToken);

            if (resolved is not null && string.Equals(payment.Provider, resolved.Provider, StringComparison.Ordinal))
            {
                // Close the door at the gateway before giving the seats away.
                GatewayPaymentState state = await resolved.Gateway.CancelAsync(payment.TransactionReference, cancellationToken);

                if (state.Status == GatewayPaymentStatus.Succeeded)
                {
                    logger.LogInformation(
                        "Order {OrderId} was paid while it was being released ({Kind}); recording the payment instead",
                        order.Id,
                        request.Kind);

                    Result<PaymentStatusResponse> applied = await sender.Send(new ApplyGatewayStateCommand(payment.Id, state), cancellationToken);

                    return applied.IsSuccess
                        ? ReleaseOutcome.PaidInstead
                        : Result.Failure<ReleaseOutcome>(applied.Error);
                }

                if (state.Status == GatewayPaymentStatus.Processing)
                {
                    // The bank is still deciding; retry the release later rather than guess.
                    return Result.Failure<ReleaseOutcome>(PaymentErrors.StillProcessing);
                }
            }
        }

        if (payment is not null)
        {
            Result canceled = payment.Cancel(dateTimeProvider.UtcNow);
            if (canceled.IsFailure && payment.Status != PaymentStatus.Failed)
            {
                return Result.Failure<ReleaseOutcome>(canceled.Error);
            }
        }

        Result closed = request.Kind == ReleaseKind.Expire
            ? order.Expire(request.Reason ?? OrderErrors.PaymentNotCompleted.Description)
            : order.Cancel(request.Reason);

        if (closed.IsFailure)
        {
            return Result.Failure<ReleaseOutcome>(closed.Error);
        }

        // OrderExpired / OrderCanceled restock the inventory and notify the customer via the outbox.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ReleaseOutcome.Released;
    }
}
