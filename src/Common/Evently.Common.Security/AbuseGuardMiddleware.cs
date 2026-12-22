using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Evently.Common.Security;

/// <summary>
/// The first line of defence, placed before logging and authentication so a flood is refused before it costs anything:
/// 1. clients that are in the penalty box get an immediate 429;
/// 2. the host sheds load (503) once too many requests are in flight;
/// 3. one client cannot exceed its request rate or its concurrent requests.
/// Probes (<c>/alive</c>, <c>/health</c>) are never limited.
/// </summary>
public sealed class AbuseGuardMiddleware(RequestDelegate next, IOptions<AbuseProtectionOptions> options, AbuseLimiters limiters, PenaltyBox penaltyBox, RateLimitResponder responder)
{
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!options.Value.Enabled || IsProbe(context.Request.Path))
        {
            await next(context);
            return;
        }

        string client = ClientKey.Resolve(context);
        if (penaltyBox.TryGetBlock(client, out TimeSpan blockedFor))
        {
            await responder.WriteAsync(context, StatusCodes.Status429TooManyRequests, blockedFor, "blocked", context.RequestAborted);
            return;
        }

        using RateLimitLease globalLease = limiters.Global.AttemptAcquire();
        if (!globalLease.IsAcquired)
        {
            await responder.WriteAsync(context, StatusCodes.Status503ServiceUnavailable, TimeSpan.FromSeconds(1), "global_concurrency", context.RequestAborted);
            return;
        }

        using RateLimitLease windowLease = limiters.ClientRate.AttemptAcquire(context);
        if (!windowLease.IsAcquired)
        {
            penaltyBox.RecordRejection(client);
            TimeSpan retry = windowLease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan after) ? after : TimeSpan.FromSeconds(options.Value.Client.WindowSeconds);
            await responder.WriteAsync(context, StatusCodes.Status429TooManyRequests, retry, "client_rate", context.RequestAborted);
            return;
        }

        using RateLimitLease concurrencyLease = limiters.ClientConcurrency.AttemptAcquire(context);
        if (!concurrencyLease.IsAcquired)
        {
            penaltyBox.RecordRejection(client);
            await responder.WriteAsync(context, StatusCodes.Status429TooManyRequests, TimeSpan.FromSeconds(1), "client_concurrency", context.RequestAborted);
            return;
        }

        await next(context);
    }

    private static bool IsProbe(PathString path) =>
        path.StartsWithSegments("/alive", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase);
}

/// <summary>The limiters of <see cref="AbuseGuardMiddleware"/>, created once and disposed with the host.</summary>
public sealed class AbuseLimiters : IDisposable
{
    public AbuseLimiters(IOptions<AbuseProtectionOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        AbuseProtectionOptions o = options.Value;

        Global = new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = o.GlobalConcurrentRequests, QueueLimit = 0 });

        ClientRate = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetSlidingWindowLimiter(ClientKey.Resolve(context), _ => Sliding(o.Client)));

        ClientConcurrency = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetConcurrencyLimiter(
                ClientKey.Resolve(context),
                _ => new ConcurrencyLimiterOptions { PermitLimit = o.ClientConcurrentRequests, QueueLimit = 0 }));
    }

    public RateLimiter Global { get; }

    public PartitionedRateLimiter<HttpContext> ClientRate { get; }

    public PartitionedRateLimiter<HttpContext> ClientConcurrency { get; }

    internal static SlidingWindowRateLimiterOptions Sliding(RateLimitRule rule) => new()
    {
        PermitLimit = rule.PermitLimit,
        Window = TimeSpan.FromSeconds(rule.WindowSeconds),
        SegmentsPerWindow = Math.Clamp(rule.WindowSeconds / 5, 2, 12),
        QueueLimit = 0,
        AutoReplenishment = true
    };

    public void Dispose()
    {
        Global.Dispose();
        ClientRate.Dispose();
        ClientConcurrency.Dispose();
    }
}
