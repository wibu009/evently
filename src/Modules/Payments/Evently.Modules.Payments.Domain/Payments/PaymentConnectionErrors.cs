using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

public static class PaymentConnectionErrors
{
    public static readonly Error UseStripeConnect = Error.Problem(
        "PaymentConnections.UseStripeConnect",
        "Connect Stripe with the 'Connect with Stripe' button: Evently no longer stores Stripe secret keys.");

    public static readonly Error NotAStripeConnection = Error.Problem(
        "PaymentConnections.NotAStripeConnection",
        "This connection was not made with Stripe Connect.");

    public static Error NotFound(Guid connectionId) =>
        Error.NotFound("PaymentConnections.NotFound", $"Payment connection {connectionId} was not found");

    public static Error InvalidLabel(int maxLength) =>
        Error.Problem("PaymentConnections.InvalidLabel", $"Enter a label of at most {maxLength} characters");

    public static readonly Error InvalidCurrencies =
        Error.Problem("PaymentConnections.InvalidCurrencies", "Specify at least one valid 3-letter ISO currency code");

    public static readonly Error InvalidProvider =
        Error.Problem("PaymentConnections.InvalidProvider", "Unsupported payment provider");

    public static readonly Error InvalidMode =
        Error.Problem("PaymentConnections.InvalidMode", "Unsupported payment mode");

    public static Error VerificationFailed(string reason) =>
        Error.Problem("PaymentConnections.VerificationFailed", $"Gateway verification failed: {reason}");

    public static readonly Error AlreadyDisabled =
        Error.Problem("PaymentConnections.AlreadyDisabled", "This payment connection is already disabled");

    public static readonly Error CooldownActive =
        Error.Conflict(
            "PaymentConnections.CooldownActive",
            "An active gateway cannot be replaced right now while published events are on sale. Rotate its keys or wait for the cooldown window to elapse.");

    public static readonly Error ProviderUnavailable =
        Error.Problem("PaymentConnections.ProviderUnavailable", "This payment provider can't be connected on this platform");

    public static readonly Error MerchantChanged =
        Error.Conflict(
            "PaymentConnections.MerchantChanged",
            "These keys belong to a different merchant account. Connect it as a new gateway instead; changing where money goes is subject to the change cooldown.");

    public static readonly Error ReplacementAlreadyWaiting =
        Error.Conflict(
            "PaymentConnections.ReplacementAlreadyWaiting",
            "Another new gateway is already waiting to take over. Cancel it first");

    public static readonly Error DuplicateActiveConnection =
        Error.Conflict(
            "PaymentConnections.DuplicateActiveConnection",
            "This account is already connected");
}
