using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Payments.Application.Payments.ApplyGatewayState;

internal sealed class ApplyGatewayStateCommandHandler(
    IPaymentRepository paymentRepository,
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

        GatewayPaymentState state = request.State;

        switch (state.Status)
        {
            case GatewayPaymentStatus.Succeeded:
            {
                if (payment.TransactionReference is null)
                {
                    return Result.Failure<PaymentStatusResponse>(PaymentErrors.SessionClosed);
                }

                if (state.AmountCaptured is not null &&
                    (state.AmountCaptured.Value != payment.Amount ||
                     !string.Equals(state.Currency, payment.Currency, StringComparison.OrdinalIgnoreCase)))
                {
                    logger.LogCritical(
                        "Payment {PaymentId} for order {OrderId}: gateway captured {Captured} {CapturedCurrency}, expected {Expected} {ExpectedCurrency}. Fulfilment blocked for manual review.",
                        payment.Id,
                        payment.OrderId,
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
                break;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        string orderStatus = payment.Status switch
        {
            PaymentStatus.Succeeded => payment.IsFullyRefunded ? "Refunded" : "Paid",
            PaymentStatus.Canceled => "Canceled",
            _ => "Pending"
        };

        return new PaymentStatusResponse(
            payment.Id,
            payment.OrderId,
            payment.Status.ToString(),
            orderStatus,
            state.Status.ToString(),
            payment.FailedAttempts,
            payment.Status == PaymentStatus.Pending ? payment.FailureReason : null);
    }
}
