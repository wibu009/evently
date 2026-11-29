#pragma warning disable CA1056 // Configuration URI properties are bound as strings from appsettings.

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

public enum PaymentProvider
{
    /// <summary>In-process simulator for local development. Refused outside Development.</summary>
    Fake,

    Stripe
}

/// <summary>
/// Bound from <c>Ticketing:Payments</c>. Secrets are supplied through environment variables
/// or user-secrets (e.g. <c>Ticketing__Payments__Stripe__SecretKey</c>), never committed.
/// Validated at startup by <see cref="PaymentsOptionsValidator"/>.
/// </summary>
public sealed class PaymentsOptions
{
    public const string SectionName = "Ticketing:Payments";

    public PaymentProvider Provider { get; init; } = PaymentProvider.Fake;

    /// <summary>When true, paid orders require an active organizer BYOPG connection (no platform fallback).</summary>
    public bool RequireOrganizerConnection { get; init; }

    /// <summary>Minimum cooldown hours between replacing active gateways while events are on sale.</summary>
    public int ConnectionChangeCooldownHours { get; init; }

    /// <summary>Public Ticketing API base URL used to render copyable webhook endpoints in Studio.</summary>
    public string PublicApiBaseUrl { get; init; } = "http://localhost:5004";

    /// <summary>Studio base URL: sellers come back here from Stripe's onboarding pages.</summary>
    public string StudioUrl { get; init; } = "http://localhost:5174";

    public StripeSettings Stripe { get; init; } = new();

    public StripeConnectSettings StripeConnect { get; init; } = new();

    public VaultSettings Vault { get; init; } = new();
}

public sealed class StripeConnectSettings
{
    /// <summary>Sellers may connect their own Stripe accounts (needs Connect enabled on Evently's Stripe account).</summary>
    public bool Enabled { get; init; }

    /// <summary>Signing secret (<c>whsec_…</c>) of the Connect webhook endpoint (events of connected accounts).</summary>
    public string WebhookSecret { get; init; } = string.Empty;
}

public sealed class VaultSettings
{
    /// <summary>Base64-encoded 256-bit (32-byte) key-encryption key (KEK) from an external KMS or environment secret.</summary>
    public string MasterKeyBase64 { get; init; } = string.Empty;
}

public sealed class StripeSettings
{
    /// <summary>Server secret (<c>sk_…</c>) or restricted key (<c>rk_…</c>). Never sent to browsers.</summary>
    public string SecretKey { get; init; } = string.Empty;

    /// <summary>Browser key (<c>pk_…</c>), served by <c>GET /payments/config</c>.</summary>
    public string PublishableKey { get; init; } = string.Empty;

    /// <summary>Webhook signing secret (<c>whsec_…</c>). Required outside Development.</summary>
    public string WebhookSecret { get; init; } = string.Empty;

    /// <summary>Explicit opt-in to run a non-Development environment (e.g. staging) on test-mode keys.</summary>
    public bool AllowTestKeysOutsideDevelopment { get; init; }

    internal bool IsTestMode => SecretKey.Contains("_test_", StringComparison.Ordinal);
}
