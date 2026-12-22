using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Evently.Common.Security;

/// <summary>
/// Application-level abuse protection shared by every host (the gateway and the APIs):
/// <list type="bullet">
/// <item><c>AddAbuseProtection</c> registers options (validated at startup), limiters, the penalty box, named rate-limit
/// policies, request timeouts and Kestrel hardening.</item>
/// <item><c>UseAbuseGuard</c> goes first in the pipeline (after forwarded headers and CORS): penalty box, load shedding,
/// per-client rate and concurrency.</item>
/// <item><c>UseAbuseProtectionPolicies</c> goes after authentication: per-user limits, the named endpoint policies and
/// request timeouts.</item>
/// </list>
/// It reduces what a single source or a small botnet can do, and keeps the host standing under load. Volumetric
/// attacks are absorbed upstream (CDN, WAF, provider mitigation); see docs.
/// </summary>
public static class AbuseProtectionExtensions
{
    public static WebApplicationBuilder AddAbuseProtection(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services
            .AddOptions<AbuseProtectionOptions>()
            .Bind(builder.Configuration.GetSection(AbuseProtectionOptions.SectionName))
            .ValidateOnStart();

        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IValidateOptions<AbuseProtectionOptions>, AbuseProtectionOptionsValidator>();
        builder.Services.AddSingleton<AbuseLimiters>();
        builder.Services.AddSingleton<PenaltyBox>();
        builder.Services.AddSingleton<RateLimitResponder>();

        builder.Services.AddRateLimiter(_ => { });
        builder.Services.AddSingleton<IConfigureOptions<RateLimiterOptions>, ConfigureRateLimiter>();

        builder.Services.AddRequestTimeouts(_ => { });
        builder.Services.AddSingleton<IConfigureOptions<RequestTimeoutOptions>, ConfigureRequestTimeouts>();

        AbuseProtectionOptions limits = builder.Configuration.GetSection(AbuseProtectionOptions.SectionName).Get<AbuseProtectionOptions>() ?? new();
        builder.WebHost.ConfigureKestrel(kestrel => ApplyKestrelLimits(kestrel, limits.Limits));

        return builder;
    }

    public static IApplicationBuilder UseAbuseGuard(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.UseMiddleware<AbuseGuardMiddleware>();
    }

    public static IApplicationBuilder UseAbuseProtectionPolicies(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseRequestTimeouts();

        return app.UseRateLimiter();
    }

    internal static void ApplyKestrelLimits(KestrelServerOptions kestrel, RequestLimitOptions limits)
    {
        // No product/version banner for scanners to key on.
        kestrel.AddServerHeader = false;

        KestrelServerLimits server = kestrel.Limits;
        server.MaxRequestBodySize = limits.MaxBodyBytes;
        server.RequestHeadersTimeout = TimeSpan.FromSeconds(limits.HeadersTimeoutSeconds);
        server.KeepAliveTimeout = TimeSpan.FromSeconds(limits.KeepAliveSeconds);
        server.MaxRequestHeaderCount = limits.MaxHeaderCount;
        server.MaxRequestHeadersTotalSize = limits.MaxHeadersBytes;
        server.MaxRequestLineSize = limits.MaxRequestLineBytes;
        server.MaxConcurrentConnections = limits.MaxConnections;

        // Slowloris and slow-read: a connection that moves fewer bytes per second than this is closed.
        server.MinRequestBodyDataRate = new MinDataRate(limits.MinBytesPerSecond, TimeSpan.FromSeconds(10));
        server.MinResponseDataRate = new MinDataRate(limits.MinBytesPerSecond, TimeSpan.FromSeconds(10));
    }

    private sealed class ConfigureRequestTimeouts(IOptions<AbuseProtectionOptions> options) : IConfigureOptions<RequestTimeoutOptions>
    {
        public void Configure(RequestTimeoutOptions timeouts)
        {
            timeouts.DefaultPolicy = new RequestTimeoutPolicy { Timeout = TimeSpan.FromSeconds(options.Value.Limits.RequestTimeoutSeconds) };
        }
    }

    private sealed class ConfigureRateLimiter(IOptions<AbuseProtectionOptions> options, PenaltyBox penaltyBox, RateLimitResponder responder) : IConfigureOptions<RateLimiterOptions>
    {
        public void Configure(RateLimiterOptions limiter)
        {
            AbuseProtectionOptions o = options.Value;

            // After authentication: one signed-in user cannot exceed its own rate however many addresses it uses.
            // Anonymous callers are already limited per client by the guard.
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                !o.Enabled || ClientKey.ResolveUser(context) is not { } user
                    ? RateLimitPartition.GetNoLimiter("anonymous")
                    : RateLimitPartition.GetSlidingWindowLimiter(user, _ => AbuseLimiters.Sliding(o.User)));

            AddPolicy(limiter, o, RateLimitPolicies.Sensitive, o.Sensitive);
            AddPolicy(limiter, o, RateLimitPolicies.Checkout, o.Checkout);
            AddPolicy(limiter, o, RateLimitPolicies.Webhook, o.Webhook);
            AddPolicy(limiter, o, RateLimitPolicies.Export, o.Export);

            limiter.OnRejected = async (context, cancellationToken) =>
            {
                HttpContext http = context.HttpContext;
                penaltyBox.RecordRejection(ClientKey.Resolve(http));

                TimeSpan retry = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan after) ? after : TimeSpan.FromSeconds(30);
                string policy = http.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName ?? "user";

                await responder.WriteAsync(http, StatusCodes.Status429TooManyRequests, retry, $"policy:{policy}", cancellationToken);
            };
        }

        private static void AddPolicy(RateLimiterOptions limiter, AbuseProtectionOptions o, string name, RateLimitRule rule) =>
            limiter.AddPolicy(name, context =>
                !o.Enabled
                    ? RateLimitPartition.GetNoLimiter("disabled")
                    : RateLimitPartition.GetSlidingWindowLimiter(ClientKey.ResolveUserOrClient(context), _ => AbuseLimiters.Sliding(rule)));
    }
}
