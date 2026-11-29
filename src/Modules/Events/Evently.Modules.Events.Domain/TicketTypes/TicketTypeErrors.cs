using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.TicketTypes;

public static class TicketTypeErrors
{
    public static Error NotFound(Guid ticketTypeId)
        => Error.NotFound("TicketTypes.NotFound", $"Ticket type with id {ticketTypeId} not found");

    public static readonly Error DetailsTooLong = Error.Problem("TicketTypes.DetailsTooLong", "Description is at most 500 characters and zone at most 60");

    public static readonly Error InvalidCompareAtPrice = Error.Problem("TicketTypes.InvalidCompareAtPrice", "The original price must be higher than the current price");

    public static readonly Error InvalidMaxPerOrder = Error.Problem("TicketTypes.InvalidMaxPerOrder", "Tickets per order must be between 1 and 50");

    public static Error TooManyPerks(int max) => Error.Problem("TicketTypes.TooManyPerks", $"A tier can list at most {max} perks and gifts");

    public static readonly Error InvalidPerk = Error.Problem("TicketTypes.InvalidPerk", "Each perk needs a title (max 80) and an optional detail (max 280)");

    public static readonly Error InvalidColor = Error.Problem("TicketTypes.InvalidColor", "The ticket color must be a hex color like #7C3AED");

    public static readonly Error InvalidBackgroundImageUrl = Error.Problem("TicketTypes.InvalidBackgroundImageUrl", "The background image URL must be a non-empty value of at most 500 characters");
}
