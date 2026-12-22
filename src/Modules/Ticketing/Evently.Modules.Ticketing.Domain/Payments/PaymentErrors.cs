using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Domain.Payments;

public static class PaymentErrors
{
    public static Error NotFound(Guid paymentId) =>
        Error.NotFound("Payments.NotFound", $"Payment with id {paymentId} not found");

    public static Error NotFoundForOrder(Guid orderId) =>
        Error.NotFound("Payments.NotFoundForOrder", $"Payment for order with id {orderId} not found");

    public static readonly Error StillProcessing = Error.Conflict(
        "Payments.StillProcessing",
        "The payment is still being processed by the bank");

    public static readonly Error ServiceUnavailable = Error.Problem(
        "Payments.ServiceUnavailable",
        "The payments service is temporarily unavailable.");
}
