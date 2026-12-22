using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;

namespace Evently.Common.Security;

/// <summary>
/// Response headers for the JSON APIs and the gateway: no content sniffing, no framing, no referrer leakage, no caching of
/// authenticated responses, HSTS over HTTPS. Existing headers are never overwritten (the gateway forwards what the
/// services already set). The restrictive Content-Security-Policy is skipped in Development, where the API reference UI
/// needs scripts.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
{
    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.Response.OnStarting(() =>
        {
            IHeaderDictionary headers = context.Response.Headers;

            SetIfMissing(headers, "X-Content-Type-Options", "nosniff");
            SetIfMissing(headers, "X-Frame-Options", "DENY");
            SetIfMissing(headers, "Referrer-Policy", "no-referrer");
            SetIfMissing(headers, "Permissions-Policy", "camera=(), geolocation=(), microphone=()");

            if (!environment.IsDevelopment())
            {
                SetIfMissing(headers, HeaderNames.ContentSecurityPolicy, "default-src 'none'; frame-ancestors 'none'");
            }

            if (context.Request.IsHttps)
            {
                SetIfMissing(headers, HeaderNames.StrictTransportSecurity, "max-age=31536000; includeSubDomains");
            }

            // What a signed-in caller receives is private: shared caches and the browser back button must not keep it.
            if (context.Request.Headers.ContainsKey(HeaderNames.Authorization))
            {
                SetIfMissing(headers, HeaderNames.CacheControl, "no-store");
            }

            return Task.CompletedTask;
        });

        return next(context);
    }

    private static void SetIfMissing(IHeaderDictionary headers, string name, string value)
    {
        if (!headers.ContainsKey(name))
        {
            headers[name] = value;
        }
    }
}

public static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseApiSecurityHeaders(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.UseMiddleware<SecurityHeadersMiddleware>();
    }
}
