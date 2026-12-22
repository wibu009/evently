#pragma warning disable CA1056 // Configuration URI properties are bound as strings from appsettings.

namespace Evently.Modules.Payments.Infrastructure.Payments;

public enum PaymentProvider
{
    Fake,
    Stripe
}

/// <summary>
/// Bound from <c>Payments</c>. Secrets are supplied through environment variables
/// or user-secrets (e.g. <c>Payments__Stripe__SecretKey</c>), never committed.
/// Validated at startup by <see cref="PaymentsOptionsValidator"/>.
/// </summary>
public sealed class PaymentsOptions
{
    public const string SectionName = "Payments";

    public PaymentProvider Provider { get; init; } = PaymentProvider.Fake;

    public bool RequireOrganizerConnection { get; init; }

    public const int MinConnectionChangeHours = 24;

    /// <summary>
    /// How long a gateway that would move money to another account waits before orders use it, and how long after a change the
    /// next one is refused. The owners get an email and can cancel in that time.
    /// </summary>
    public int ConnectionChangeCooldownHours { get; init; } = MinConnectionChangeHours;

    public string PublicApiBaseUrl { get; init; } = "http://localhost:5006";

    public string StorefrontUrl { get; init; } = "http://localhost:5173";

    public string StudioUrl { get; init; } = "http://localhost:5174";

    /// <summary>Shared secret of the service-to-service calls from Ticketing. Development has a public default; anywhere else it must be set.</summary>
    public string InternalApiKey { get; init; } = DevelopmentInternalApiKey;

    /// <summary>The public key that works in Development only: it is in the repository, so it protects nothing.</summary>
    public const string DevelopmentInternalApiKey = "evently-internal-dev-key";

    public const int MinInternalApiKeyLength = 32;

    public StripeSettings Stripe { get; init; } = new();

    public StripeConnectSettings StripeConnect { get; init; } = new();

    public VaultSettings Vault { get; init; } = new();
}

public sealed class StripeConnectSettings
{
    public bool Enabled { get; init; }

    public string WebhookSecret { get; init; } = string.Empty;
}

public sealed class VaultSettings
{
    public string MasterKeyBase64 { get; init; } = string.Empty;
}

public sealed class StripeSettings
{
    public string SecretKey { get; init; } = string.Empty;

    public string PublishableKey { get; init; } = string.Empty;

    public string WebhookSecret { get; init; } = string.Empty;

    public bool AllowTestKeysOutsideDevelopment { get; init; }

    internal bool IsTestMode => SecretKey.Contains("_test_", StringComparison.Ordinal);
}
