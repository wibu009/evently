namespace Evently.Common.Security;

/// <summary>
/// Names of the shared rate-limit policies. Attach one to an endpoint with
/// <c>.RequireRateLimiting(RateLimitPolicies.Sensitive)</c>. Every anonymous, expensive or email-sending endpoint needs one;
/// everything else is covered by the baseline per-client and per-user limits.
/// </summary>
public static class RateLimitPolicies
{
    public const string Sensitive = "sensitive";

    public const string Checkout = "checkout";

    public const string Webhook = "webhook";

    public const string Export = "export";
}
