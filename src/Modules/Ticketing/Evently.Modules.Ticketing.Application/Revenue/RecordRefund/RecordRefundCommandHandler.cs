using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Revenue;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordRefund;

internal sealed class RecordRefundCommandHandler(
    IOrderPaymentReplicaStore paymentReplicaStore,
    IRevenueLedgerRepository ledger,
    ISellerFeeAccountRepository feeAccountRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RecordRefundCommand>
{
    public async Task<Result> Handle(RecordRefundCommand request, CancellationToken cancellationToken)
    {
        OrderPaymentReplica? payment = await paymentReplicaStore.GetAsync(request.PaymentId, cancellationToken);
        if (payment is null)
        {
            return Result.Failure(PaymentErrors.NotFound(request.PaymentId));
        }

        IReadOnlyList<RevenueEntry> sale = await ledger.GetSaleEntriesAsync(payment.OrderId, cancellationToken);
        if (sale.Count == 0)
        {
            // Nothing was booked (free order, or refunded before the sale was recorded).
            return Result.Success();
        }

        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await ledger.LockOrganizationAsync(sale[0].OrganizationId, cancellationToken);

        if (await ledger.HasSourceAsync(request.RefundId, cancellationToken))
        {
            return Result.Success();
        }

        IReadOnlyList<(Guid OrderItemId, decimal Gross, decimal Fee)> refund = PlatformFeeCalculator.ForRefund(
            [.. sale.Select(s => (s.OrderItemId, s.Gross, s.Fee))],
            payment.Amount,
            request.Amount);

        DateTime utcNow = dateTimeProvider.UtcNow;
        ledger.InsertRange(refund.Select(r => RevenueEntry.Refund(
            sale.First(s => s.OrderItemId == r.OrderItemId),
            request.RefundId,
            r.Gross,
            r.Fee,
            request.IsFinal,
            utcNow)));

        decimal totalFeeRefunded = -refund.Sum(r => r.Fee);
        // Fees split off at the gateway come back with the gateway refund (Stripe refund_application_fee).
        if (totalFeeRefunded > decimal.Zero && payment.PaymentConnectionId is not null && payment.PlatformFeeCollected is null)
        {
            SellerFeeAccount? account = await feeAccountRepository.GetAsync(sale[0].OrganizationId, payment.Currency, cancellationToken);
            account?.RecordFeeRefunded(totalFeeRefunded, utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
