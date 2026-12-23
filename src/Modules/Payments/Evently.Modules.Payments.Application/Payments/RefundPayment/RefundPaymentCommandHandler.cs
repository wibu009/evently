using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Domain.Payments;
using System.Data.Common;

namespace Evently.Modules.Payments.Application.Payments.RefundPayment;

internal sealed class RefundPaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RefundPaymentCommand>
{
    public async Task<Result> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        Payment? payment = await paymentRepository.GetWithLockAsync(request.PaymentId, cancellationToken);
        if (payment is null)
        {
            return Result.Failure(PaymentErrors.NotFound(request.PaymentId));
        }

        if (payment.Dispute == PaymentDisputeStatus.Open)
        {
            return Result.Failure(PaymentErrors.DisputeOpen);
        }

        decimal refundAmount = request.Amount ?? payment.RefundableAmount;

        Result<Guid> result = payment.Refund(refundAmount, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        refundRepository.Insert(PaymentRefund.Request(result.Value, payment, refundAmount, dateTimeProvider.UtcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
