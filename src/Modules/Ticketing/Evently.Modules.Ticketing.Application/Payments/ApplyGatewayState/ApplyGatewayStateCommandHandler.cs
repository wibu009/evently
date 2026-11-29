using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;

internal sealed class ApplyGatewayStateCommandHandler(
    IPaymentRepository paymentRepository,
    IOrderRepository orderRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ILogger<ApplyGatewayStateCommandHandler> logger)
    : ICommandHandler<ApplyGatewayStateCommand, PaymentStatusResponse>
{
    public async Task<Result<PaymentStatusResponse>> Handle(ApplyGatewayStateCommand request, CancellationToken cancellationToken)
    {
        Payment? payment = await paymentRepository.GetAsync(request.PaymentId, cancellationToken);
        if (payment is null)
        {
            return Result.Failure<PaymentStatusResponse>(PaymentErrors.NotFound(request.PaymentId));
        }

        Order? order = await orderRepository.GetAsync(payment.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure<PaymentStatusResponse>(OrderErrors.NotFound(payment.OrderId));
        }

        GatewayPaymentState state = request.State;

        switch (state.Status)
        {
            case GatewayPaymentStatus.Succeeded:
            {
                if (payment.TransactionReference is null)
                {
                    return Result.Failure<PaymentStatusResponse>(PaymentErrors.SessionClosed);
                }

                // Defence in depth: the gateway session was created with the server-side amount,
                // but a capture that does not match the order must never fulfil it.
                if (state.AmountCaptured is not null &&
                    (state.AmountCaptured.Value != payment.Amount ||
                     !string.Equals(state.Currency, payment.Currency, StringComparison.OrdinalIgnoreCase)))
                {
                    logger.LogCritical(
                        "Payment {PaymentId} for order {OrderId}: gateway captured {Captured} {CapturedCurrency}, expected {Expected} {ExpectedCurrency}. Fulfilment blocked for manual review.",
                        payment.Id,
                        order.Id,
                        state.AmountCaptured,
                        state.Currency,
                        payment.Amount,
                        payment.Currency);

                    return Result.Failure<PaymentStatusResponse>(PaymentErrors.AmountMismatch);
                }

                Result succeeded = payment.Succeed(payment.TransactionReference, dateTimeProvider.UtcNow);
                if (succeeded.IsFailure)
                {
                    return Result.Failure<PaymentStatusResponse>(succeeded.Error);
                }

                // Money that arrives after the order expired or was canceled is recorded on the
                // payment only. The fulfilment saga refunds it and the order is never reopened.
                if (order.Status == OrderStatus.Pending)
                {
                    Result paid = order.MarkAsPaid();
                    if (paid.IsFailure)
                    {
                        return Result.Failure<PaymentStatusResponse>(paid.Error);
                    }
                }

                break;
            }

            case GatewayPaymentStatus.Declined when payment.Status == PaymentStatus.Pending:
            {
                Result recorded = payment.RecordFailedAttempt(
                    state.FailureReason ?? "The payment was declined.",
                    state.AttemptReference ?? $"{payment.TransactionReference}:{payment.FailedAttempts + 1}");

                if (recorded.IsFailure)
                {
                    return Result.Failure<PaymentStatusResponse>(recorded.Error);
                }

                break;
            }

            default:
                // Awaiting the customer, processing or canceled: nothing to record.
                break;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new PaymentStatusResponse(
            payment.Id,
            order.Id,
            payment.Status.ToString(),
            order.Status.ToString(),
            state.Status.ToString(),
            payment.FailedAttempts,
            payment.Status == PaymentStatus.Pending ? payment.FailureReason : null);
    }
}
