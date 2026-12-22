using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace Evently.Common.Security;

/// <summary>
/// Who a request counts against. The address is the one after trusted forwarded-header processing, so a client cannot
/// choose it through <c>X-Forwarded-For</c>. An IPv6 address counts as its /64: a single subscriber owns 2^64 addresses,
/// and per-address limits would be trivially bypassed.
/// </summary>
public static class ClientKey
{
    public static string Resolve(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IPAddress? address = context.Connection.RemoteIpAddress;
        if (address is null)
        {
            return "ip:unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            byte[] bytes = address.GetAddressBytes();
            Array.Clear(bytes, 8, 8);
            address = new IPAddress(bytes);

            return $"ip:{address}/64";
        }

        return $"ip:{address}";
    }

    /// <summary>The authenticated user, or null for anonymous callers.</summary>
    public static string? ResolveUser(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.User.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        string? subject = context.User.FindFirstValue("sub") ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        return string.IsNullOrWhiteSpace(subject) ? null : $"user:{subject}";
    }

    /// <summary>The user when signed in (a stable identity), otherwise the client address.</summary>
    public static string ResolveUserOrClient(HttpContext context) => ResolveUser(context) ?? Resolve(context);

    /// <summary>A short, non-reversible label for logs (addresses are personal data).</summary>
    public static string Label(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..10].ToLowerInvariant();
}
