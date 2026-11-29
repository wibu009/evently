using Evently.Modules.Ticketing.Application.Abstractions.Payments;

namespace Evently.Modules.Ticketing.Application.Payments.RefundPayment;

internal static class GatewayRefund
{
    /// <summary>Payments of free orders never touched a gateway.</summary>
    public const string NoGatewayProvider = "none";

    public static async Task ExecuteAsync(
        IPaymentGateway paymentGateway,
        string provider,
        string transactionReference,
        decimal amount,
        string currency,
        Guid refundId,
        CancellationToken cancellationToken)
    {
        if (provider == NoGatewayProvider || amount <= decimal.Zero)
        {
            return;
        }

        // Refunding through a different gateway than the one that captured the money is
        // impossible; failing loudly keeps the message in the outbox for an operator.
        if (!string.Equals(provider, paymentGateway.Provider, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Refund {refundId} belongs to the '{provider}' gateway but '{paymentGateway.Provider}' is configured.");
        }

        await paymentGateway.RefundAsync(transactionReference, amount, currency, refundId, cancellationToken);
    }
}
