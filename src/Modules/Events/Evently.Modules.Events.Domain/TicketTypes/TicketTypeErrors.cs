using System.Globalization;
using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.TicketTypes;

public static class TicketTypeErrors
{
    public static Error NotFound(Guid ticketTypeId)
        => Error.NotFound("TicketTypes.NotFound", $"Ticket type with id {ticketTypeId} not found");

    public static Error UnsupportedCurrency(string currency) => Error.Problem("TicketTypes.UnsupportedCurrency", $"Tickets can't be sold in {currency}");

    public static Error CurrencyMismatch(string eventCurrency) => Error.Problem(
        "TicketTypes.CurrencyMismatch",
        $"This event sells in {eventCurrency}. All its tiers use one currency.");

    public static Error PriceHasTooManyDecimals(string currency, int decimals) => Error.Problem(
        "TicketTypes.PriceHasTooManyDecimals",
        decimals == 0 ? $"Prices in {currency} are whole numbers" : $"Prices in {currency} have at most {decimals} decimals");

    public static Error PriceOutOfRange(decimal lowest, decimal highest, string currency) => Error.Problem(
        "TicketTypes.PriceOutOfRange",
        string.Create(CultureInfo.InvariantCulture, $"A paid ticket costs between {lowest:#,0.##} and {highest:#,0.##} {currency}. Use 0 for a free one."));

    /// <summary>The same problem, found while publishing: says which tier to fix.</summary>
    public static Error InTier(string tierName, Error error) => Error.Problem(error.Code, $"Tier \"{tierName}\": {error.Description}");

    public static readonly Error DetailsTooLong = Error.Problem("TicketTypes.DetailsTooLong", "Description is at most 500 characters and zone at most 60");

    public static readonly Error InvalidCompareAtPrice = Error.Problem("TicketTypes.InvalidCompareAtPrice", "The original price must be higher than the current price");

    public static readonly Error InvalidMaxPerOrder = Error.Problem("TicketTypes.InvalidMaxPerOrder", "Tickets per order must be between 1 and 50");

    public static Error TooManyPerks(int max) => Error.Problem("TicketTypes.TooManyPerks", $"A tier can list at most {max} perks and gifts");

    public static readonly Error InvalidPerk = Error.Problem("TicketTypes.InvalidPerk", "Each perk needs a title (max 80) and an optional detail (max 280)");

    public static readonly Error InvalidColor = Error.Problem("TicketTypes.InvalidColor", "The ticket color must be a hex color like #7C3AED");

    public static readonly Error InvalidBackgroundImageUrl = Error.Problem("TicketTypes.InvalidBackgroundImageUrl", "The background image URL must be a non-empty value of at most 500 characters");
}
