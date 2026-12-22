namespace Evently.Common.Security;

/// <summary>Where a host sits: the public edge (gateway) or a service behind it.</summary>
public enum AbuseProtectionRole
{
    /// <summary>Behind the gateway: client addresses come from forwarded headers of a trusted proxy.</summary>
    Service = 0,

    /// <summary>The public entry point: client addresses are the socket address (or a trusted proxy's header).</summary>
    Edge = 1
}

/// <summary>A sliding-window limit: <see cref="PermitLimit"/> requests per <see cref="WindowSeconds"/>.</summary>
public sealed class RateLimitRule
{
    public int PermitLimit { get; init; }

    public int WindowSeconds { get; init; } = 60;
}

/// <summary>Escalating temporary blocks for clients that keep hitting limits.</summary>
public sealed class PenaltyOptions
{
    public bool Enabled { get; init; } = true;

    /// <summary>Rejections within <see cref="RejectionWindowSeconds"/> that start a block.</summary>
    public int RejectionsToBlock { get; init; } = 30;

    public int RejectionWindowSeconds { get; init; } = 60;

    /// <summary>First block; every further block inside <see cref="StrikeMemorySeconds"/> doubles it up to the maximum.</summary>
    public int BlockSeconds { get; init; } = 60;

    public int MaxBlockSeconds { get; init; } = 3600;

    public int StrikeMemorySeconds { get; init; } = 3600;

    /// <summary>Upper bound on tracked clients, so rotating addresses cannot exhaust memory.</summary>
    public int MaxTrackedClients { get; init; } = 50_000;
}

/// <summary>Transport hardening applied to Kestrel (slow-request, oversized-request and connection-flood protection).</summary>
public sealed class RequestLimitOptions
{
    public long MaxBodyBytes { get; init; } = 1_048_576;

    public int RequestTimeoutSeconds { get; init; } = 30;

    public int HeadersTimeoutSeconds { get; init; } = 15;

    /// <summary>Minimum body upload and response speed; slower connections are closed (slowloris).</summary>
    public int MinBytesPerSecond { get; init; } = 240;

    public int MaxHeaderCount { get; init; } = 64;

    public int MaxHeadersBytes { get; init; } = 32_768;

    public int MaxRequestLineBytes { get; init; } = 8_192;

    public int KeepAliveSeconds { get; init; } = 60;

    public long MaxConnections { get; init; } = 5_000;
}

/// <summary>
/// Bound from <c>AbuseProtection</c>. Application-level protection against floods and abuse: per-client and per-user
/// rate limits, concurrency limits, load shedding, escalating blocks and transport hardening. It complements, and does
/// not replace, network-level protection (CDN/WAF, provider DDoS mitigation). Validated at startup.
/// </summary>
public sealed class AbuseProtectionOptions
{
    public const string SectionName = "AbuseProtection";

    /// <summary>Must stay true outside Development.</summary>
    public bool Enabled { get; init; } = true;

    public AbuseProtectionRole Role { get; init; } = AbuseProtectionRole.Service;

    /// <summary>Edge only: a load balancer or CDN sits in front, so its address range must be trusted for forwarded headers.</summary>
    public bool BehindProxy { get; init; }

    /// <summary>Requests per window from one client (an IPv6 /64 counts as one client), before authentication.</summary>
    public RateLimitRule Client { get; init; } = new() { PermitLimit = 600, WindowSeconds = 60 };

    /// <summary>Requests per window from one authenticated user.</summary>
    public RateLimitRule User { get; init; } = new() { PermitLimit = 1200, WindowSeconds = 60 };

    /// <summary>Requests one client may have in flight at once (bounds slow-endpoint exhaustion).</summary>
    public int ClientConcurrentRequests { get; init; } = 48;

    /// <summary>Requests in flight on this host before new ones are shed with 503 (protects the host itself).</summary>
    public int GlobalConcurrentRequests { get; init; } = 1500;

    /// <summary>Sign-up, abuse reports, invitations, payment connections, refunds: anything that sends email or moves trust.</summary>
    public RateLimitRule Sensitive { get; init; } = new() { PermitLimit = 10, WindowSeconds = 60 };

    /// <summary>Carts, orders, payment start, transfers, waiting lists.</summary>
    public RateLimitRule Checkout { get; init; } = new() { PermitLimit = 30, WindowSeconds = 60 };

    /// <summary>Payment provider webhooks (signature checked as well); bursts are expected.</summary>
    public RateLimitRule Webhook { get; init; } = new() { PermitLimit = 300, WindowSeconds = 60 };

    /// <summary>CSV exports, statements and evidence bundles.</summary>
    public RateLimitRule Export { get; init; } = new() { PermitLimit = 6, WindowSeconds = 60 };

    public PenaltyOptions Penalty { get; init; } = new();

    public RequestLimitOptions Limits { get; init; } = new();
}
