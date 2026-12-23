namespace Evently.Modules.Payments.Domain.Payments;

/// <summary>
/// The provider keys a payment can carry. A payment is matched to its gateway by the exact key, so whatever a caller or a
/// setting sends ("Fake", "Stripe") is turned into the key here, before it is stored.
/// </summary>
public static class PaymentProviders
{
    /// <summary>A free order: there is nothing to charge.</summary>
    public const string None = "none";

    private static readonly string[] Keys =
        [None, .. Enum.GetValues<PaymentConnectionProvider>().Select(PaymentConnection.ProviderKey)];

    /// <returns>The key, or null when no such provider exists.</returns>
    public static string? FindKey(string provider) =>
        Array.Find(Keys, key => string.Equals(key, provider.Trim(), StringComparison.OrdinalIgnoreCase));
}
