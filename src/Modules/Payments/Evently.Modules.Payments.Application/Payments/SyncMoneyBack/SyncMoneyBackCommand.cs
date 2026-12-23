using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;

namespace Evently.Modules.Payments.Application.Payments.SyncMoneyBack;

/// <summary>
/// Applies what the gateway says about money that went back: refunds that failed later, refunds the seller made in the
/// gateway's dashboard, and disputes. The caller read <paramref name="MoneyBack"/> from the gateway, never from a webhook body.
/// </summary>
public sealed record SyncMoneyBackCommand(Guid PaymentId, GatewayMoneyBack MoneyBack) : ICommand;

internal sealed class SyncMoneyBackCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<SyncMoneyBackCommand>
{
    public async Task<Result> Handle(SyncMoneyBackCommand request, CancellationToken cancellationToken)
    {
        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        Payment? payment = await paymentRepository.GetWithLockAsync(request.PaymentId, cancellationToken);
        if (payment is null)
        {
            return Result.Failure(PaymentErrors.NotFound(request.PaymentId));
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        List<PaymentRefund> known = [.. await refundRepository.GetForPaymentAsync(payment.Id, cancellationToken)];

        foreach (GatewayRefundRecord record in request.MoneyBack.Refunds)
        {
            ApplyRefund(payment, known, record, utcNow);
        }

        if (request.MoneyBack.Dispute is { } dispute)
        {
            ApplyDispute(payment, known, dispute, utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    private void ApplyRefund(Payment payment, List<PaymentRefund> known, GatewayRefundRecord record, DateTime utcNow)
    {
        PaymentRefund? refund = known.Find(r => r.Id == record.RefundId || r.ProviderReference == record.Reference);

        if (refund is not null)
        {
            if (record.Failed)
            {
                refund.HandToSeller(record.FailureReason ?? "The buyer's bank returned the refund.", utcNow);
            }
            else
            {
                refund.Succeed(record.Reference, utcNow);
            }

            return;
        }

        // Carries an Evently refund id without a record: refunded before refunds had records, so it is already in the total.
        if (record.Failed || record.RefundId is not null)
        {
            return;
        }

        Book(payment, known, record.Amount, PaymentRefundSource.Provider, record.Reference, utcNow);
    }

    private void ApplyDispute(Payment payment, List<PaymentRefund> known, GatewayDispute dispute, DateTime utcNow)
    {
        payment.ApplyDispute(dispute.Status, utcNow);

        if (payment.Dispute != PaymentDisputeStatus.Lost || known.Exists(r => r.ProviderReference == dispute.Reference))
        {
            return;
        }

        // The bank took the money: what was still waiting to be refunded has reached the buyer that way.
        decimal covered = decimal.Zero;
        foreach (PaymentRefund waiting in known.Where(r => r.Status == PaymentRefundStatus.Pending && covered + r.Amount <= dispute.Amount))
        {
            waiting.Succeed(null, utcNow);
            covered += waiting.Amount;
        }

        Book(payment, known, dispute.Amount - covered, PaymentRefundSource.Dispute, dispute.Reference, utcNow);
    }

    private void Book(Payment payment, List<PaymentRefund> known, decimal amount, PaymentRefundSource source, string reference, DateTime utcNow)
    {
        decimal booked = payment.RecordMoneyBack(amount, utcNow);
        if (booked <= decimal.Zero)
        {
            return;
        }

        var refund = PaymentRefund.AlreadySent(payment, booked, source, reference, utcNow);
        refundRepository.Insert(refund);
        known.Add(refund);
    }
}
