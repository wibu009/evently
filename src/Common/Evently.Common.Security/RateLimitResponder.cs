using System.Diagnostics.Metrics;
using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;

namespace Evently.Common.Security;

/// <summary>Writes 429/503 answers: ProblemDetails, <c>Retry-After</c>, nothing internal, readable by the browser apps.</summary>
public sealed class RateLimitResponder(IConfiguration configuration, IHostEnvironment environment)
{
    private static readonly Meter Meter = new("Evently.AbuseProtection");
    private static readonly Counter<long> Rejected = Meter.CreateCounter<long>("evently.abuse.rejected", description: "Requests refused by abuse protection");

    private readonly string[] _allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

    public static void Count(string reason) => Rejected.Add(1, new KeyValuePair<string, object?>("reason", reason));

    public async Task WriteAsync(HttpContext context, int statusCode, TimeSpan retryAfter, string reason, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        Count(reason);
        if (context.Response.HasStarted)
        {
            return;
        }

        int seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
        context.Response.StatusCode = statusCode;
        context.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        context.Response.Headers.CacheControl = "no-store";
        AllowBrowserToRead(context);

        var problem = new ProblemDetails
        {
            Type = statusCode == StatusCodes.Status429TooManyRequests
                ? "https://www.rfc-editor.org/rfc/rfc6585#section-4"
                : "https://www.rfc-editor.org/rfc/rfc9110#section-15.6.4",
            Title = statusCode == StatusCodes.Status429TooManyRequests ? "Too many requests" : "Service busy",
            Status = statusCode,
            Detail = "Too many requests. Wait a moment and try again."
        };

        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);
    }

    /// <summary>
    /// The edge answers before CORS middleware runs, so a refusal would reach the browser as an opaque network error.
    /// Echo the origin only when it is one of the configured front ends (any origin in Development, like the APIs).
    /// </summary>
    private void AllowBrowserToRead(HttpContext context)
    {
        string? origin = context.Request.Headers.Origin;
        if (string.IsNullOrEmpty(origin))
        {
            return;
        }

        bool allowed = environment.IsDevelopment() || Array.Exists(_allowedOrigins, o => string.Equals(o, origin, StringComparison.OrdinalIgnoreCase));
        if (!allowed)
        {
            return;
        }

        context.Response.Headers.AccessControlAllowOrigin = origin;
        context.Response.Headers.AccessControlExposeHeaders = HeaderNames.RetryAfter;
        context.Response.Headers.Append(HeaderNames.Vary, HeaderNames.Origin);
    }
}
