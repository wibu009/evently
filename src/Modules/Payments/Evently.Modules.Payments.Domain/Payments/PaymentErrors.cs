using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

public static class PaymentErrors
{
    public static Error NotFound(Guid paymentId) => Error.NotFound("Payments.NotFound", $"Payment with id {paymentId} not found");

    public static Error NotFoundForOrder(Guid orderId) => Error.NotFound("Payments.NotFoundForOrder", $"Payment for order with id {orderId} not found");

    public static readonly Error AlreadyRefunded = Error.Problem("Payments.AlreadyRefunded", "Payment is already refunded");

    public static readonly Error NotEnoughFunds = Error.Problem("Payments.NotEnoughFunds", "There is not enough funds to refund");

    public static readonly Error NotPending = Error.Problem("Payments.NotPending", "The payment is not in pending status");

    public static readonly Error NotSucceeded = Error.Problem("Payments.NotSucceeded", "The payment is not in succeeded status and cannot be refunded");

    public static readonly Error NotFoundByReference = Error.NotFound(
        "Payments.NotFoundByReference",
        "No payment matches the gateway reference");

    public static readonly Error StillProcessing = Error.Conflict(
        "Payments.StillProcessing",
        "The payment is still being processed by the bank");

    public static Error ProviderMismatch(string expected, string actual) =>
        Error.Problem("Payments.ProviderMismatch", $"The payment belongs to the '{expected}' gateway, not '{actual}'");

    public static readonly Error UnknownProvider = Error.Problem(
        "Payments.UnknownProvider",
        "The payment provider is not supported");

    public static readonly Error GatewayPaymentAlreadyAttached = Error.Conflict(
        "Payments.GatewayPaymentAlreadyAttached",
        "A different gateway payment is already attached to this payment");

    public static readonly Error AmountMismatch = Error.Problem(
        "Payments.AmountMismatch",
        "The amount captured by the gateway does not match the order total");

    public static readonly Error SessionClosed = Error.Conflict(
        "Payments.SessionClosed",
        "This payment can no longer be completed");

    public static Error RefundHasTooManyDecimals(string currency) => Error.Problem(
        "Payments.RefundHasTooManyDecimals",
        $"The refund amount has more decimals than {currency} allows");

    public static readonly Error RefundNotFound = Error.NotFound("Payments.RefundNotFound", "Refund not found");

    public static readonly Error RefundNotOwedBySeller = Error.Conflict(
        "Payments.RefundNotOwedBySeller",
        "The payment gateway handles this refund; there is nothing to pay by hand");

    public static readonly Error DisputeOpen = Error.Conflict(
        "Payments.DisputeOpen",
        "The buyer's bank is deciding a dispute about this payment. Answer it in your payment gateway instead of refunding: the bank returns the money itself if the buyer wins");

    public static readonly Error InvalidRefundAmount = Error.Problem("Payments.InvalidRefundAmount", "The refund amount must be greater than zero");

    public static readonly Error ConnectionUnavailable = Error.Problem(
        "Payments.ConnectionUnavailable",
        "The organizer's payment gateway is temporarily unavailable. Please try again later or contact the organizer.");
}
