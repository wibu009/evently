using Evently.Common.Domain;
using Evently.Common.Domain.Money;

namespace Evently.Modules.Events.Domain.TicketTypes;

/// <summary>What a ticket may cost: free, or an amount the currency can express and a gateway will charge.</summary>
public static class TicketPrice
{
    public static Result Check(decimal price, string currency)
    {
        if (Currencies.Find(currency) is not { } known)
        {
            return Result.Failure(TicketTypeErrors.UnsupportedCurrency(currency));
        }

        if (!Currencies.IsExact(price, known.Code))
        {
            return Result.Failure(TicketTypeErrors.PriceHasTooManyDecimals(known.Code, known.Decimals));
        }

        if (price != decimal.Zero && (price < known.LowestPrice || price > Currencies.HighestPrice))
        {
            return Result.Failure(TicketTypeErrors.PriceOutOfRange(known.LowestPrice, Currencies.HighestPrice, known.Code));
        }

        return Result.Success();
    }
}
