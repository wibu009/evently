using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationEvents.Payments;

namespace Evently.Modules.Payments.Application.Payments.RefundOrderPayment;

internal sealed class RefundOrderPaymentCommandHandler(
    IPaymentRepository paymentRepository,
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

        if (payment.RefundableAmount > decimal.Zero)
        {
            Result<Guid> refunded = payment.Refund(payment.RefundableAmount, dateTimeProvider.UtcNow);
            if (refunded.IsFailure)
            {
                return Result.Failure(refunded.Error);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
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
                    Guid.Empty,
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
