using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Evently.Common.Security;

/// <summary>
/// Fails startup on an unsafe abuse-protection setup instead of discovering it during an attack. Outside Development:
/// protection must be on, and a host that depends on forwarded client addresses must say which proxies it trusts, because
/// otherwise every user would share the proxy's address (one flood would lock everyone out) or, worse, a client could
/// choose its own address.
/// </summary>
internal sealed class AbuseProtectionOptionsValidator(IHostEnvironment environment, IConfiguration configuration) : IValidateOptions<AbuseProtectionOptions>
{
    public ValidateOptionsResult Validate(string? name, AbuseProtectionOptions options)
    {
        List<string> failures = [];

        CheckRule(failures, nameof(options.Client), options.Client);
        CheckRule(failures, nameof(options.User), options.User);
        CheckRule(failures, nameof(options.Sensitive), options.Sensitive);
        CheckRule(failures, nameof(options.Checkout), options.Checkout);
        CheckRule(failures, nameof(options.Webhook), options.Webhook);
        CheckRule(failures, nameof(options.Export), options.Export);

        if (options.ClientConcurrentRequests is < 1 or > 10_000)
        {
            failures.Add("AbuseProtection:ClientConcurrentRequests must be between 1 and 10000.");
        }

        if (options.GlobalConcurrentRequests is < 1 or > 100_000)
        {
            failures.Add("AbuseProtection:GlobalConcurrentRequests must be between 1 and 100000.");
        }

        PenaltyOptions penalty = options.Penalty;
        if (penalty.RejectionsToBlock < 1 || penalty.RejectionWindowSeconds < 1 || penalty.BlockSeconds < 1 ||
            penalty.MaxBlockSeconds < penalty.BlockSeconds || penalty.StrikeMemorySeconds < 1 || penalty.MaxTrackedClients < 100)
        {
            failures.Add("AbuseProtection:Penalty values must be positive, MaxBlockSeconds >= BlockSeconds and MaxTrackedClients >= 100.");
        }

        RequestLimitOptions limits = options.Limits;
        if (limits.MaxBodyBytes < 1024 || limits.RequestTimeoutSeconds < 1 || limits.HeadersTimeoutSeconds < 1 ||
            limits.MinBytesPerSecond < 1 || limits.MaxHeaderCount < 8 || limits.MaxHeadersBytes < 1024 ||
            limits.MaxRequestLineBytes < 512 || limits.KeepAliveSeconds < 1 || limits.MaxConnections < 1)
        {
            failures.Add("AbuseProtection:Limits values are out of range.");
        }

        if (!environment.IsDevelopment())
        {
            if (!options.Enabled)
            {
                failures.Add("AbuseProtection:Enabled must be true outside Development.");
            }

            bool needsTrustedProxies = options.Role == AbuseProtectionRole.Service || options.BehindProxy;
            string[] networks = configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [];
            string[] proxies = configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];

            if (needsTrustedProxies && networks.Length == 0 && proxies.Length == 0)
            {
                failures.Add("ForwardedHeaders:KnownNetworks or KnownProxies must list the trusted proxy (the gateway or load balancer); without it every client shares the proxy's address.");
            }

            if (Array.Exists(networks, IsTooBroad))
            {
                failures.Add("ForwardedHeaders:KnownNetworks must not trust the whole internet (a client could choose its own address).");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static void CheckRule(List<string> failures, string name, RateLimitRule rule)
    {
        if (rule.PermitLimit is < 1 or > 1_000_000 || rule.WindowSeconds is < 1 or > 86_400)
        {
            failures.Add($"AbuseProtection:{name} needs PermitLimit 1-1000000 and WindowSeconds 1-86400.");
        }
    }

    private static bool IsTooBroad(string cidr)
    {
        string[] parts = cidr.Split('/');
        if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out IPAddress? prefix) || !int.TryParse(parts[1], out int length))
        {
            return false;
        }

        return prefix.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? length < 16 : length < 8;
    }
}
