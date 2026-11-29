using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Domain.Orders;

public static class OrderErrors
{
    public static Error NotFound(Guid orderId) => Error.NotFound("Orders.NotFound", $"Order with id {orderId} not found");
    public static readonly Error TicketsAlreadyIssues = Error.Problem("Orders.TicketsAlreadyIssues", "Tickets for this order are already issued");
    public static readonly Error NotPending = Error.Problem("Orders.NotPending", "The order is not in pending status");
    public static readonly Error NotPaid = Error.Problem("Orders.NotPaid", "The order is not in paid status");
    public static readonly Error AlreadyCanceled = Error.Problem("Orders.AlreadyCanceled", "The order was already canceled");
    public static readonly Error AlreadyExpired = Error.Problem("Orders.AlreadyExpired", "The order was already expired");
    public static readonly Error AlreadyRefunded = Error.Problem("Orders.AlreadyRefunded", "The order was already refunded");
    public static readonly Error AlreadyPaid = Error.Conflict("Orders.AlreadyPaid", "The order is already paid");

    public static readonly Error InventoryBusy = Error.Conflict(
        "Orders.InventoryBusy",
        "These tickets are being reserved by someone else right now. Please try again in a moment.");

    public static readonly Error MixedOrganizers = Error.Problem(
        "Orders.MixedOrganizers",
        "An order can only contain tickets from one organizer. Check out the other tickets separately.");

    public static readonly Error PaymentNotCompleted = Error.Problem("Orders.PaymentNotCompleted", "The payment for this order has not been completed yet");

    public static readonly Error EventUnderReview = Error.Problem(
        "Orders.EventUnderReview",
        "This event is being reviewed by Evently and is not accepting orders yet.");

    public static readonly Error EventTakenDown = Error.Problem(
        "Orders.EventTakenDown",
        "This event has been removed for policy or legal compliance reasons and is no longer accepting orders.");
}
