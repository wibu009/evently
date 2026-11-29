using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Revenue;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordSale;

internal sealed class RecordSaleCommandHandler(
    IOrderRepository orderRepository,
    ITicketTypeRepository ticketTypeRepository,
    IRevenueLedgerRepository ledger,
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

        List<OrderItem> items = [.. order.OrderItems];
        IReadOnlyList<decimal> nets = PlatformFeeCalculator.AllocateNet([.. items.Select(i => i.Price)], order.NetPrice);

        var lines = new List<SaleLine>(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            TicketType? ticketType = await ticketTypeRepository.GetAsync(items[i].TicketTypeId, cancellationToken);
            lines.Add(new SaleLine(items[i].Id, ticketType?.EventId ?? Guid.Empty, items[i].TicketTypeId, items[i].Quantity, nets[i]));
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        decimal yearGross = await ledger.GetYearGrossAsync(order.OrganizationId, order.Currency, utcNow.Year, cancellationToken);

        IReadOnlyList<LedgerAmounts> amounts = PlatformFeeCalculator.ForSale(feeOptions.Value.ToPolicy(), yearGross, lines);

        ledger.InsertRange(amounts.Select(a => RevenueEntry.Sale(order.OrganizationId, order.Id, a, order.Currency, utcNow)));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
