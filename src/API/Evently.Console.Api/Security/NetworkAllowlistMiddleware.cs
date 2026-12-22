using System.Net;
using Microsoft.Extensions.Options;

namespace Evently.Console.Api.Security;

/// <summary>
/// Refuses clients outside <see cref="ConsoleOptions.AllowedNetworks"/> before anything else runs, with the answer of a
/// missing page. The address is the one after trusted forwarded-header processing, so a client cannot choose it.
/// </summary>
internal sealed class NetworkAllowlistMiddleware(
    RequestDelegate next,
    IOptions<ConsoleOptions> options,
    ILogger<NetworkAllowlistMiddleware> logger)
{
    private readonly IPNetwork[] _networks = [.. options.Value.AllowedNetworks.Select(n => IPNetwork.Parse(n))];

    public Task InvokeAsync(HttpContext context)
    {
        IPAddress? address = context.Connection.RemoteIpAddress;
        if (address is { IsIPv4MappedToIPv6: true })
        {
            address = address.MapToIPv4();
        }

        if (address is not null && Array.Exists(_networks, n => n.Contains(address)))
        {
            return next(context);
        }

        logger.LogWarning("Refused a Console request from outside the allowed networks");
        context.Response.StatusCode = StatusCodes.Status404NotFound;

        return Task.CompletedTask;
    }
}
