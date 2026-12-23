using Evently.Common.Domain.Money;

namespace Evently.Modules.Ticketing.Domain.Revenue;

/// <summary>
/// How Evently is paid. An organization sells for free until its gross revenue in the calendar
/// year reaches <see cref="FreeRevenueThresholdPerYear"/>; above it every paid ticket costs
/// <see cref="Rate"/> of its price plus <see cref="FixedPerPaidTicket"/>, never more than
/// <see cref="CapRate"/> of the price. The organizer pays the fee (it is taken from the payout),
/// so the buyer always pays the price the organizer set. Free tickets never pay a fee.
/// </summary>
/// <remarks>
/// The rates are the same everywhere; the two money amounts are set per currency (rounded equivalents of USD 10,000 and
/// USD 0.25), because the same number is worth very different things. The threshold is tracked per currency an
/// organization sells in: nothing is converted.
/// </remarks>
public sealed record PlatformFeePolicy(
    string Currency,
    decimal FreeRevenueThresholdPerYear,
    decimal Rate,
    decimal FixedPerPaidTicket,
    decimal CapRate)
{
    public const decimal DefaultRate = 0.02m;

    public const decimal DefaultCapRate = 0.05m;

    private static readonly Dictionary<string, (decimal Threshold, decimal Fixed)> Amounts = new(StringComparer.Ordinal)
    {
        ["USD"] = (10_000m, 0.25m),
        ["EUR"] = (10_000m, 0.25m),
        ["GBP"] = (8_000m, 0.20m),
        ["CHF"] = (9_000m, 0.20m),
        ["SEK"] = (100_000m, 2.50m),
        ["NOK"] = (100_000m, 2.50m),
        ["DKK"] = (70_000m, 1.75m),
        ["CAD"] = (14_000m, 0.35m),
        ["AUD"] = (15_000m, 0.40m),
        ["NZD"] = (16_000m, 0.40m),
        ["SGD"] = (13_000m, 0.35m),
        ["HKD"] = (78_000m, 2m),
        ["JPY"] = (1_500_000m, 40m),
        ["KRW"] = (13_000_000m, 350m),
        ["VND"] = (250_000_000m, 6_000m),
        ["THB"] = (350_000m, 9m),
        ["MYR"] = (45_000m, 1.10m),
        ["PHP"] = (550_000m, 14m),
        ["IDR"] = (160_000_000m, 4_000m),
        ["INR"] = (850_000m, 20m)
    };

    /// <summary>The published plan in a currency. Orders in a currency Evently no longer offers keep the USD numbers.</summary>
    public static PlatformFeePolicy For(string currency)
    {
        string code = Currencies.Normalize(currency);
        (decimal threshold, decimal perTicket) = Amounts.GetValueOrDefault(code, Amounts[Currencies.Default]);

        return new PlatformFeePolicy(code, threshold, DefaultRate, perTicket, DefaultCapRate);
    }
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
            decimal fee = Currencies.Round(decimal.Min(capped * chargeable, line.Gross), policy.Currency);

            return new LedgerAmounts(line, fee);
        })];
    }

    /// <summary>
    /// Splits an order's discounted total over its items in proportion to their list price; the
    /// last item absorbs the rounding so the lines always add up to <paramref name="orderNet"/>.
    /// </summary>
    public static IReadOnlyList<decimal> AllocateNet(IReadOnlyList<decimal> itemPrices, decimal orderNet, string currency)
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
            allocated[i] = Currencies.Round(orderNet * itemPrices[i] / total, currency);
            sum += allocated[i];
        }

        allocated[^1] = orderNet - sum;

        return allocated;
    }

    /// <summary>
    /// Splits a refund over the lines of an order: over the tickets given back where there are any, otherwise in proportion
    /// to what is left of each line. Evently returns its fee in the same proportion. A line never gives back more than it
    /// still has, and the refund that empties a line takes exactly the rest, so an order refunded in full ends at zero.
    /// </summary>
    public static IReadOnlyList<RefundedLine> ForRefund(
        IReadOnlyList<RefundableLine> lines,
        decimal refundAmount,
        string currency,
        bool returnsFee = true)
    {
        decimal left = lines.Sum(l => l.GrossLeft);
        decimal amount = decimal.Min(refundAmount, left);
        if (amount <= decimal.Zero)
        {
            return [];
        }

        bool byTicket = lines.Any(l => l.GivenBack > decimal.Zero);
        decimal[] weights = [.. lines.Select(l => byTicket ? l.GivenBack : l.GrossLeft)];
        decimal[] gross = new decimal[lines.Count];

        if (amount < left)
        {
            decimal totalWeight = weights.Sum();
            for (int i = 0; i < lines.Count; i++)
            {
                gross[i] = decimal.Min(lines[i].GrossLeft, Currencies.Round(amount * weights[i] / totalWeight, currency));
            }

            Settle(gross, [.. lines.Select(l => l.GrossLeft)], amount - gross.Sum());
        }
        else
        {
            gross = [.. lines.Select(l => l.GrossLeft)];
        }

        decimal[] fees = returnsFee ? FeesFor(lines, gross, currency) : new decimal[lines.Count];

        return [.. lines
            .Select((line, i) => new RefundedLine(line.OrderItemId, -gross[i], -fees[i]))
            .Where(l => l.Gross != decimal.Zero)];
    }

    /// <summary>Puts what rounding lost or added on the last lines that have room for it.</summary>
    private static void Settle(decimal[] amounts, decimal[] limits, decimal difference)
    {
        for (int i = amounts.Length - 1; i >= 0 && difference != decimal.Zero; i--)
        {
            decimal change = decimal.Clamp(difference, -amounts[i], limits[i] - amounts[i]);
            amounts[i] += change;
            difference -= change;
        }
    }

    /// <summary>The fee of the whole refund is rounded once, not once per line.</summary>
    private static decimal[] FeesFor(IReadOnlyList<RefundableLine> lines, decimal[] gross, string currency)
    {
        decimal[] limits = [.. lines.Select((line, i) => gross[i] == decimal.Zero ? decimal.Zero : line.FeeLeft)];
        decimal[] exact = [.. lines.Select((line, i) => gross[i] == line.GrossLeft || line.Gross <= decimal.Zero
            ? limits[i]
            : decimal.Min(limits[i], line.Fee * gross[i] / line.Gross))];
        decimal[] fees = [.. exact.Select((fee, i) => decimal.Min(limits[i], Currencies.Round(fee, currency)))];
        Settle(fees, limits, Currencies.Round(exact.Sum(), currency) - fees.Sum());

        return fees;
    }
}

/// <summary>One sold line of an order and what earlier refunds left of it.</summary>
/// <param name="GivenBack">The value of the tickets this refund takes back from the line.</param>
public sealed record RefundableLine(Guid OrderItemId, decimal Gross, decimal Fee, decimal GrossLeft, decimal FeeLeft, decimal GivenBack = 0)
{
    public static RefundableLine Untouched(Guid orderItemId, decimal gross, decimal fee) => new(orderItemId, gross, fee, gross, fee);
}

/// <summary>Negative amounts to book.</summary>
public sealed record RefundedLine(Guid OrderItemId, decimal Gross, decimal Fee);
