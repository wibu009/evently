using Evently.Common.Domain.Money;
using Evently.Modules.Ticketing.Domain.Revenue;

namespace Evently.Modules.Ticketing.Domain.Refunds;

/// <summary>One line of an order, as far as refunds care.</summary>
public sealed record OrderLine(Guid OrderItemId, Guid TicketTypeId, decimal Quantity, decimal Price);

public static class TicketShares
{
    /// <summary>
    /// Splits what was paid for an order over its tickets, discount included. The shares are whole amounts of the currency,
    /// always add up to <paramref name="paid"/> and never change, whichever tickets were given back before.
    /// </summary>
    /// <param name="tickets">Every ticket of the order, the ones given back too.</param>
    public static IReadOnlyList<TicketShare> Of(
        IEnumerable<OrderLine> lines,
        decimal paid,
        string currency,
        IEnumerable<(Guid TicketId, Guid TicketTypeId)> tickets)
    {
        List<OrderLine> ordered = [.. lines.OrderBy(l => l.OrderItemId)];
        IReadOnlyList<decimal> nets = PlatformFeeCalculator.AllocateNet([.. ordered.Select(l => l.Price)], paid, currency);
        ILookup<Guid, Guid> byType = tickets.OrderBy(t => t.TicketId).ToLookup(t => t.TicketTypeId, t => t.TicketId);

        var taken = new Dictionary<Guid, int>();
        List<TicketShare> shares = [];
        for (int i = 0; i < ordered.Count; i++)
        {
            OrderLine line = ordered[i];
            int skip = taken.GetValueOrDefault(line.TicketTypeId);
            int quantity = (int)line.Quantity;
            taken[line.TicketTypeId] = skip + quantity;

            int position = 0;
            foreach (Guid ticketId in byType[line.TicketTypeId].Skip(skip).Take(quantity))
            {
                decimal amount = Currencies.Round(nets[i] * (position + 1) / quantity, currency) - Currencies.Round(nets[i] * position / quantity, currency);
                shares.Add(new TicketShare(ticketId, line.OrderItemId, line.TicketTypeId, amount));
                position++;
            }
        }

        return shares;
    }
}
