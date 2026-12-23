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

    public static Error DifferentCurrency(string cartCurrency) => Error.Conflict(
        "Carts.DifferentCurrency",
        $"Your cart is in {cartCurrency}. Check those tickets out or clear the cart before adding tickets in another currency.");

    public static readonly Error PaymentGatewayNotConfigured = Error.Problem(
        "Carts.PaymentGatewayNotConfigured",
        "This organizer has not connected an active payment gateway for this currency yet.");

    public static readonly Error OrganizerBillingBlocked = Error.Problem(
        "Carts.OrganizerBillingBlocked",
        "Paid ticket sales for this organizer are paused due to overdue platform fee settlement.");

    public static readonly Error EventUnderReview = Error.Problem(
        "Carts.EventUnderReview",
        "This event is being reviewed by Evently. Tickets go on sale once the review is complete.");

    public static readonly Error EventCanceled = Error.Problem("Carts.EventCanceled", "This event was canceled");

    public static readonly Error EventEnded = Error.Problem("Carts.EventEnded", "This event is over");

    public static readonly Error EventTakenDown = Error.Problem(
        "Carts.EventTakenDown",
        "This event has been removed for policy or legal compliance reasons and tickets are no longer on sale.");
}
