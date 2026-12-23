using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using System.Data.Common;

namespace Evently.Modules.Payments.Application.Payments.RefundOrderPayment;

internal sealed class RefundOrderPaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    IDateTimeProvider dateTimeProvider,
    IEventBus eventBus,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RefundOrderPaymentCommand>
{
    public async Task<Result> Handle(RefundOrderPaymentCommand request, CancellationToken cancellationToken)
    {
        Payment? payment = await paymentRepository.GetForOrderAsync(request.OrderId, cancellationToken);
        if (payment is null)
        {
            return Result.Failure(PaymentErrors.NotFoundForOrder(request.OrderId));
        }

        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        payment = (await paymentRepository.GetWithLockAsync(payment.Id, cancellationToken))!;

        // Looked up while holding the lock: the same request sent twice at once must not count as "nothing left to refund".
        if (request.RefundId is { } known && await refundRepository.GetAsync(known, cancellationToken) is not null)
        {
            return Result.Success();
        }

        if (payment.RefundableAmount > decimal.Zero)
        {
            // The organizer may have refunded part of it in the meantime: never more than what is left.
            decimal amount = decimal.Min(request.Amount ?? payment.RefundableAmount, payment.RefundableAmount);
            Result<Guid> refunded = payment.Refund(amount, dateTimeProvider.UtcNow, request.RefundId);
            if (refunded.IsFailure)
            {
                return Result.Failure(refunded.Error);
            }

            refundRepository.Insert(PaymentRefund.Request(refunded.Value, payment, amount, dateTimeProvider.UtcNow));

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result.Success();
        }

        // Already fully refunded (e.g. direct payment refund before order cancellation) or $0 payment:
        // emit the integration event so Ticketing/OrderFulfillmentSaga can finish idempotently.
        if (payment.IsFullyRefunded || payment.Amount == decimal.Zero)
        {
            DateTime now = dateTimeProvider.UtcNow;
            await eventBus.PublishAsync(
                new PaymentRefundedIntegrationEvent(
                    Guid.CreateVersion7(),
                    now,
                    payment.Id,
                    payment.OrderId,
                    payment.OrganizationId,
                    request.RefundId ?? Guid.Empty,
                    decimal.Zero,
                    payment.AmountRefunded ?? decimal.Zero,
                    payment.Amount,
                    payment.Currency,
                    payment.PaymentConnectionId,
                    payment.PlatformFeeCollected,
                    isFullyRefunded: true,
                    payment.RefundedAtUtc ?? now),
                cancellationToken);
        }

        return Result.Success();
    }
}
