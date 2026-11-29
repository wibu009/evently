using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Evently.ServiceDefaults;

/// <summary>
/// Real client addresses behind the gateway / load balancer. Only proxies listed in configuration are trusted
/// (<c>ForwardedHeaders:KnownNetworks</c> as CIDR, <c>ForwardedHeaders:KnownProxies</c> as IPs); a request from
/// anywhere else keeps its socket address, so a client can't spoof <c>X-Forwarded-For</c>. Used as evidence (seller
/// agreement acceptance) and for rate limiting, so it must be right.
/// </summary>
public static class ForwardedHeadersExtensions
{
    public static IHostApplicationBuilder AddTrustedForwardedHeaders(this IHostApplicationBuilder builder)
    {
        IConfigurationSection section = builder.Configuration.GetSection("ForwardedHeaders");
        string[] networks = section.GetSection("KnownNetworks").Get<string[]>() ?? [];
        string[] proxies = section.GetSection("KnownProxies").Get<string[]>() ?? [];

        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 2;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();

            foreach (string cidr in networks)
            {
                string[] parts = cidr.Split('/');
                if (parts.Length == 2 && IPAddress.TryParse(parts[0], out IPAddress? prefix) && int.TryParse(parts[1], out int length))
                {
                    options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, length));
                }
            }

            foreach (string proxy in proxies)
            {
                if (IPAddress.TryParse(proxy, out IPAddress? address))
                {
                    options.KnownProxies.Add(address);
                }
            }

            // Loopback is always a trusted hop (sidecars, local reverse proxies).
            options.KnownProxies.Add(IPAddress.Loopback);
            options.KnownProxies.Add(IPAddress.IPv6Loopback);
        });

        return builder;
    }
}
