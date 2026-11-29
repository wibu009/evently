using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Carts;

public static class CartErrors
{
    public static readonly Error Empty = Error.NotFound("Carts.Empty", "Cart is empty");

    public static readonly Error OrganizerSuspended = Error.Problem(
        "Carts.OrganizerSuspended",
        "Sales for this organizer are paused. Tickets you already hold stay valid.");

    public static readonly Error SellerNotReady = Error.Problem(
        "Carts.SellerNotReady",
        "This organizer can't take payments yet. Free tickets are still available.");

    public static readonly Error DifferentOrganizer = Error.Conflict(
        "Carts.DifferentOrganizer",
        "Your cart already holds tickets from another organizer. Check those out or clear the cart first.");
}
