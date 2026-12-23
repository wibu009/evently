using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Payments.Application.Payments.ExecuteRefund;

/// <summary>
/// Sends one pending refund to the gateway. Safe to repeat: a refund that already left the pending state is skipped and the
/// refund id is the gateway's idempotency key.
/// </summary>
public sealed record ExecuteRefundCommand(Guid PaymentId, Guid RefundId, decimal Amount) : ICommand;

internal sealed class ExecuteRefundCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    IPaymentGatewayResolver gatewayResolver,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ILogger<ExecuteRefundCommandHandler> logger)
    : ICommandHandler<ExecuteRefundCommand>
{
    private const string CannotReverse = "This payment method cannot be refunded by the gateway.";

    public async Task<Result> Handle(ExecuteRefundCommand request, CancellationToken cancellationToken)
    {
        Payment? payment = await paymentRepository.GetAsync(request.PaymentId, cancellationToken);
        if (payment is null)
        {
            return Result.Failure(PaymentErrors.NotFound(request.PaymentId));
        }

        PaymentRefund? refund = await refundRepository.GetAsync(request.RefundId, cancellationToken);
        if (refund is null)
        {
            // Announced before refunds had a record of their own.
            refund = PaymentRefund.Request(request.RefundId, payment, request.Amount, dateTimeProvider.UtcNow);
            refundRepository.Insert(refund);
        }

        if (refund.Status == PaymentRefundStatus.Pending)
        {
            await SendAsync(payment, refund, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    private async Task SendAsync(Payment payment, PaymentRefund refund, CancellationToken cancellationToken)
    {
        if (payment.Provider == PaymentProviders.None || payment.TransactionReference is null || refund.Amount <= decimal.Zero)
        {
            refund.Succeed(null, dateTimeProvider.UtcNow);
            return;
        }

        // The bank is already deciding about this money: refunding now could pay the buyer twice.
        if (payment.Dispute == PaymentDisputeStatus.Open)
        {
            refund.Postpone("Waiting for the bank's decision on the dispute.", dateTimeProvider.UtcNow);
            return;
        }

        try
        {
            ResolvedPaymentGateway? resolved = await gatewayResolver.ResolveForPaymentAsync(
                payment.PaymentConnectionId,
                payment.Provider,
                cancellationToken);

            if (resolved is null || !string.Equals(payment.Provider, resolved.Provider, StringComparison.Ordinal))
            {
                refund.RecordFailedAttempt("The seller's payment gateway is no longer connected.", dateTimeProvider.UtcNow);
                return;
            }

            if (!resolved.Gateway.SupportsRefunds)
            {
                refund.HandToSeller(CannotReverse, dateTimeProvider.UtcNow);
                return;
            }

            GatewayRefundResult result = await resolved.Gateway.RefundAsync(
                payment.TransactionReference,
                refund.Amount,
                refund.Currency,
                refund.Id,
                cancellationToken);

            switch (result.Outcome)
            {
                case GatewayRefundOutcome.Accepted:
                    refund.Succeed(result.Reference, dateTimeProvider.UtcNow);
                    break;
                case GatewayRefundOutcome.Failed:
                    refund.HandToSeller(result.Reason ?? CannotReverse, dateTimeProvider.UtcNow);
                    break;
                default:
                    logger.LogError("The gateway refused refund {RefundId}: {Reason}", refund.Id, result.Reason);
                    refund.RecordFailedAttempt(result.Reason ?? "The gateway refused the refund.", dateTimeProvider.UtcNow);
                    break;
            }
        }
        catch (GatewayAuthenticationException exception)
        {
            logger.LogError(exception, "Refund {RefundId}: the gateway rejected the credentials", refund.Id);
            refund.RecordFailedAttempt("The payment gateway rejected the seller's credentials.", dateTimeProvider.UtcNow);

            if (payment.PaymentConnectionId is { } connectionId)
            {
                await gatewayResolver.MarkConnectionDegradedAsync(connectionId, exception.Message, cancellationToken);
            }
        }
        catch (GatewayUnavailableException exception)
        {
            logger.LogError(exception, "Refund {RefundId}: the gateway is unavailable", refund.Id);
            refund.RecordFailedAttempt("The payment gateway is unavailable.", dateTimeProvider.UtcNow);
        }
    }
}
