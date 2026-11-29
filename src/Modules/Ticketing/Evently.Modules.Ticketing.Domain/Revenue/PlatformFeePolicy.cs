namespace Evently.Modules.Ticketing.Domain.Revenue;

/// <summary>
/// How Evently is paid. An organization sells for free until its gross revenue in the calendar
/// year reaches <see cref="FreeRevenueThresholdPerYear"/>; above it every paid ticket costs
/// <see cref="Rate"/> of its price plus <see cref="FixedPerPaidTicket"/>, never more than
/// <see cref="CapRate"/> of the price. The organizer pays the fee (it is taken from the payout),
/// so the buyer always pays the price the organizer set. Free tickets never pay a fee.
/// </summary>
/// <remarks>
/// Amounts are in the order's currency. The threshold is tracked per currency an organization
/// sells in (no FX conversion yet).
/// </remarks>
public sealed record PlatformFeePolicy(
    decimal FreeRevenueThresholdPerYear,
    decimal Rate,
    decimal FixedPerPaidTicket,
    decimal CapRate)
{
    public static readonly PlatformFeePolicy Default = new(10_000m, 0.02m, 0.25m, 0.05m);
}

/// <summary>One order item as sold: <paramref name="Gross"/> is what the buyer paid for it, after discounts.</summary>
public sealed record SaleLine(Guid OrderItemId, Guid EventId, Guid TicketTypeId, decimal Quantity, decimal Gross);

public sealed record LedgerAmounts(SaleLine Line, decimal Fee)
{
    public decimal Net => Line.Gross - Fee;
}

public static class PlatformFeeCalculator
{
    /// <summary>
    /// Fees for an order. Only the part of the order above the yearly free threshold is charged:
    /// an order that crosses the threshold pays the fee on its share above it.
    /// </summary>
    public static IReadOnlyList<LedgerAmounts> ForSale(PlatformFeePolicy policy, decimal yearGrossBefore, IReadOnlyList<SaleLine> lines)
    {
        decimal orderGross = lines.Sum(l => l.Gross);
        if (orderGross <= decimal.Zero)
        {
            return [.. lines.Select(l => new LedgerAmounts(l, decimal.Zero))];
        }

        decimal above = decimal.Max(decimal.Zero, yearGrossBefore + orderGross - policy.FreeRevenueThresholdPerYear);
        decimal chargeable = decimal.Min(1m, above / orderGross);

        return [.. lines.Select(line =>
        {
            if (line.Gross <= decimal.Zero || chargeable == decimal.Zero)
            {
                return new LedgerAmounts(line, decimal.Zero);
            }

            decimal raw = (policy.Rate * line.Gross) + (policy.FixedPerPaidTicket * line.Quantity);
            decimal capped = decimal.Min(raw, policy.CapRate * line.Gross);
            decimal fee = Money(decimal.Min(capped * chargeable, line.Gross));

            return new LedgerAmounts(line, fee);
        })];
    }

    /// <summary>
    /// Splits an order's discounted total over its items in proportion to their list price; the
    /// last item absorbs the rounding so the lines always add up to <paramref name="orderNet"/>.
    /// </summary>
    public static IReadOnlyList<decimal> AllocateNet(IReadOnlyList<decimal> itemPrices, decimal orderNet)
    {
        decimal total = itemPrices.Sum();
        if (itemPrices.Count == 0 || total <= decimal.Zero)
        {
            return [.. itemPrices.Select(_ => decimal.Zero)];
        }

        decimal[] allocated = new decimal[itemPrices.Count];
        decimal sum = decimal.Zero;
        for (int i = 0; i < itemPrices.Count - 1; i++)
        {
            allocated[i] = Money(orderNet * itemPrices[i] / total);
            sum += allocated[i];
        }

        allocated[^1] = orderNet - sum;

        return allocated;
    }

    /// <summary>
    /// Negative entries for a refund of <paramref name="refundAmount"/> out of <paramref name="paidAmount"/>:
    /// gross and fee are both returned pro rata (Evently refunds its fee on refunded sales).
    /// </summary>
    public static IReadOnlyList<(Guid OrderItemId, decimal Gross, decimal Fee)> ForRefund(
        IReadOnlyList<(Guid OrderItemId, decimal Gross, decimal Fee)> sale,
        decimal paidAmount,
        decimal refundAmount)
    {
        if (sale.Count == 0 || paidAmount <= decimal.Zero || refundAmount <= decimal.Zero)
        {
            return [];
        }

        decimal share = decimal.Min(1m, refundAmount / paidAmount);
        var result = new List<(Guid, decimal, decimal)>(sale.Count);
        decimal grossSum = decimal.Zero;
        decimal feeSum = decimal.Zero;
        decimal totalFee = sale.Sum(s => s.Fee);

        for (int i = 0; i < sale.Count; i++)
        {
            bool last = i == sale.Count - 1;
            decimal gross = last ? refundAmount - grossSum : Money(sale[i].Gross * share);
            decimal fee = last ? Money(totalFee * share) - feeSum : Money(sale[i].Fee * share);
            grossSum += gross;
            feeSum += fee;
            result.Add((sale[i].OrderItemId, -gross, -fee));
        }

        return result;
    }

    private static decimal Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
