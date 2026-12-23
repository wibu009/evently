using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Evently.Common.Infrastructure.Data;

/// <summary>
/// Two people changed the same thing at once and the database refused the second change. That is a conflict to retry, not
/// a server failure. Register it before the handler of last resort.
/// </summary>
public sealed class ConcurrencyExceptionHandler(ILogger<ConcurrencyExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // The request pipeline wraps what a handler throws.
        if (exception is not DbUpdateConcurrencyException && exception.InnerException is not DbUpdateConcurrencyException)
        {
            return false;
        }

        // The endpoint's own name, never the path: a caller could put line breaks in it and forge log entries.
        string? endpoint = httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint?.DisplayName;
        logger.LogWarning("A change through {Endpoint} lost against a simultaneous one", endpoint);

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Type = "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.8",
                Title = "General.ChangedMeanwhile",
                Detail = "This was changed by someone else at the same moment. Reload and try again."
            },
            cancellationToken);

        return true;
    }
}
