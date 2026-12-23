using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Revenue;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordSale;

internal sealed class RecordSaleCommandHandler(
    IOrderRepository orderRepository,
    ITicketTypeRepository ticketTypeRepository,
    IOrderPaymentReplicaStore paymentReplicaStore,
    IRevenueLedgerRepository ledger,
    ISellerFeeAccountRepository feeAccountRepository,
    IOrganizationStatusStore statusStore,
    IDateTimeProvider dateTimeProvider,
    IOptions<PlatformFeeOptions> feeOptions,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RecordSaleCommand>
{
    public async Task<Result> Handle(RecordSaleCommand request, CancellationToken cancellationToken)
    {
        Order? order = await orderRepository.GetAsync(request.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(OrderErrors.NotFound(request.OrderId));
        }

        if (order.OrderItems.Count == 0)
        {
            return Result.Success();
        }

        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        // The free threshold is a running total: one writer per organization at a time.
        await ledger.LockOrganizationAsync(order.OrganizationId, cancellationToken);

        if (await ledger.HasSourceAsync(order.Id, cancellationToken))
        {
            return Result.Success();
        }

        // The same order as TicketShares: a ticket is refunded with exactly the money booked for it here.
        List<OrderItem> items = [.. order.OrderItems.OrderBy(i => i.Id)];
        IReadOnlyList<decimal> nets = PlatformFeeCalculator.AllocateNet([.. items.Select(i => i.Price)], order.NetPrice, order.Currency);

        var lines = new List<SaleLine>(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            TicketType? ticketType = await ticketTypeRepository.GetAsync(items[i].TicketTypeId, cancellationToken);
            lines.Add(new SaleLine(items[i].Id, ticketType?.EventId ?? Guid.Empty, items[i].TicketTypeId, items[i].Quantity, nets[i]));
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        decimal yearGross = await ledger.GetYearGrossAsync(order.OrganizationId, order.Currency, utcNow.Year, cancellationToken);

        IReadOnlyList<LedgerAmounts> amounts = PlatformFeeCalculator.ForSale(feeOptions.Value.For(order.Currency), yearGross, lines);

        ledger.InsertRange(amounts.Select(a => RevenueEntry.Sale(order.OrganizationId, order.Id, a, order.Currency, utcNow)));

        decimal totalFee = amounts.Sum(a => a.Fee);
        OrderPaymentReplica? payment = await paymentReplicaStore.GetForOrderAsync(order.Id, cancellationToken);

        // The gateway already split part (or all) of the fee off the payment: only the rest is owed.
        decimal collectedAtGateway = payment?.PlatformFeeCollected ?? decimal.Zero;
        decimal owed = totalFee - collectedAtGateway;

        if (owed < decimal.Zero)
        {
            // More was split off than the fee came to (the order fell under the free threshold): credit the seller.
            SellerFeeAccount account = await GetOrCreateAccountAsync(order, utcNow, cancellationToken);
            _ = account.TopUpCredits(-owed, utcNow);
        }
        else if (owed > decimal.Zero)
        {
            bool isVerified = await statusStore.IsVerifiedAsync(order.OrganizationId, cancellationToken);
            bool autoSettled = payment?.PaymentConnectionId is null;

            SellerFeeAccount account = await GetOrCreateAccountAsync(order, utcNow, cancellationToken);
            account.RecordFeeAccrued(owed, isVerified, autoSettled, utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<SellerFeeAccount> GetOrCreateAccountAsync(Order order, DateTime utcNow, CancellationToken cancellationToken)
    {
        SellerFeeAccount? account = await feeAccountRepository.GetAsync(order.OrganizationId, order.Currency, cancellationToken);
        if (account is not null)
        {
            return account;
        }

        bool isVerified = await statusStore.IsVerifiedAsync(order.OrganizationId, cancellationToken);
        account = SellerFeeAccount.Create(
            order.OrganizationId,
            order.Currency,
            isVerified ? FeeBillingMode.MonthlyInvoice : FeeBillingMode.PrepaidCredits,
            utcNow);
        feeAccountRepository.Insert(account);

        return account;
    }
}
