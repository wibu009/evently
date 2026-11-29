using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Revenue;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordRefund;

internal sealed class RecordRefundCommandHandler(
    IPaymentRepository paymentRepository,
    IRevenueLedgerRepository ledger,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RecordRefundCommand>
{
    public async Task<Result> Handle(RecordRefundCommand request, CancellationToken cancellationToken)
    {
        Payment? payment = await paymentRepository.GetAsync(request.PaymentId, cancellationToken);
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

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
