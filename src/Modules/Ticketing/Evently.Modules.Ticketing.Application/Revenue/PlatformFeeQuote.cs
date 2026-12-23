using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Revenue;

namespace Evently.Modules.Ticketing.Application.Revenue;

/// <summary>
/// Evently's fee on an order as it would be booked now, for gateways that split it off the payment itself
/// (Stripe Connect application fee). The sale records the exact fee later; any difference (another order crossed the
/// free threshold in between) is settled on the seller's fee account.
/// </summary>
internal static class PlatformFeeQuote
{
    internal static async Task<decimal> ForOrderAsync(
        Order order,
        IRevenueLedgerRepository ledger,
        PlatformFeePolicy policy,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        List<OrderItem> items = [.. order.OrderItems];
        if (items.Count == 0 || order.NetPrice <= decimal.Zero)
        {
            return decimal.Zero;
        }

        IReadOnlyList<decimal> nets = PlatformFeeCalculator.AllocateNet([.. items.Select(i => i.Price)], order.NetPrice, order.Currency);
        var lines = items
            .Select((item, i) => new SaleLine(item.Id, Guid.Empty, item.TicketTypeId, item.Quantity, nets[i]))
            .ToList();

        decimal yearGross = await ledger.GetYearGrossAsync(order.OrganizationId, order.Currency, utcNow.Year, cancellationToken);

        return PlatformFeeCalculator.ForSale(policy, yearGross, lines).Sum(a => a.Fee);
    }
}
