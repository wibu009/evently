using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Payments.RefundPayment;
using Evently.Modules.Payments.Domain.Payments;
using MediatR;

namespace Evently.Modules.Payments.Application.Payments.ExecuteRefund;

/// <summary>Retries a refund the gateway has not taken yet, or reminds a seller who still owes a buyer money.</summary>
public sealed record ProcessDueRefundCommand(Guid RefundId) : ICommand;

internal sealed class ProcessDueRefundCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    RefundEmails emails,
    ISender sender,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ProcessDueRefundCommand>
{
    public async Task<Result> Handle(ProcessDueRefundCommand request, CancellationToken cancellationToken)
    {
        PaymentRefund? refund = await refundRepository.GetAsync(request.RefundId, cancellationToken);
        if (refund is null)
        {
            return Result.Failure(PaymentErrors.RefundNotFound);
        }

        if (refund.Status == PaymentRefundStatus.Pending)
        {
            return await sender.Send(new ExecuteRefundCommand(refund.PaymentId, refund.Id, refund.Amount), cancellationToken);
        }

        Payment? payment = await paymentRepository.GetAsync(refund.PaymentId, cancellationToken);
        if (payment is not null && refund.Status == PaymentRefundStatus.SellerMustPay)
        {
            refund.RecordReminder(dateTimeProvider.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await emails.SellerMustPayAsync(payment, refund, reminder: true, cancellationToken);
        }

        return Result.Success();
    }
}
