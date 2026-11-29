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

    public StripeSettings Stripe { get; init; } = new();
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
