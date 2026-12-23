using System.Net;
using System.Security.Claims;
using Evently.Common.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Common.Security.UnitTests;

/// <summary>A minimal host with the same pipeline order as the real ones, and a controllable client address and user.</summary>
internal static class TestApp
{
    public const string IpHeader = "X-Test-Ip";
    public const string UserHeader = "X-Test-User";

    public static async Task<WebApplication> StartAsync(
        Dictionary<string, string?> configuration,
        string environment = "Development",
        TimeProvider? timeProvider = null,
        TaskCompletionSource? gate = null,
        bool securityHeaders = false)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(configuration);

        if (timeProvider is not null)
        {
            builder.Services.AddSingleton(timeProvider);
        }

        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            options.KnownProxies.Add(IPAddress.Loopback);
        });
        builder.AddAbuseProtection();

        WebApplication app = builder.Build();

        // The test transport has no sockets: the "client" and "user" come from headers.
        app.Use((context, next) =>
        {
            if (context.Request.Headers.TryGetValue(IpHeader, out Microsoft.Extensions.Primitives.StringValues ip))
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(ip.ToString());
            }

            if (context.Request.Headers.TryGetValue(UserHeader, out Microsoft.Extensions.Primitives.StringValues user))
            {
                context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", user.ToString())], "test"));
            }

            return next(context);
        });

        app.UseForwardedHeaders();
        if (securityHeaders)
        {
            app.UseApiSecurityHeaders();
        }

        app.UseAbuseGuard();
        app.UseAbuseProtectionPolicies();

        app.MapGet("/ok", () => "ok");
        app.MapGet("/alive", () => "alive");
        app.MapGet("/framed", (HttpContext context) =>
        {
            context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
            context.Response.Headers.CacheControl = "public, max-age=60";
            return "framed";
        });
        app.MapGet("/sensitive", () => "ok").RequireRateLimiting(RateLimitPolicies.Sensitive);
        app.MapGet("/slow", async () =>
        {
            if (gate is not null)
            {
                await gate.Task;
            }

            return "done";
        });

        await app.StartAsync();

        return app;
    }

    public static Dictionary<string, string?> Config(params (string Key, string Value)[] values)
    {
        Dictionary<string, string?> config = [];
        foreach ((string key, string value) in values)
        {
            config[$"AbuseProtection:{key}"] = value;
        }

        return config;
    }

    public static async Task<HttpResponseMessage> GetAsync(this HttpClient client, string path, string? ip = null, string? user = null, string? forwardedFor = null, string? origin = null, string? authorization = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (ip is not null)
        {
            request.Headers.Add(IpHeader, ip);
        }

        if (user is not null)
        {
            request.Headers.Add(UserHeader, user);
        }

        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        if (authorization is not null)
        {
            request.Headers.Add("Authorization", authorization);
        }

        return await client.SendAsync(request);
    }
}

/// <summary>A clock the tests move by hand (only <see cref="GetUtcNow"/> is used by the penalty box).</summary>
internal sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}
