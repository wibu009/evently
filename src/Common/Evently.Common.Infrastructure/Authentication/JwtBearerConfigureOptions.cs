using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Evently.Common.Infrastructure.Authentication;

internal sealed class JwtBearerConfigureOptions(IConfiguration configuration, HostIdentity host) : IConfigureNamedOptions<JwtBearerOptions>
{
    private const string ConfigurationSectionName = "Authentication";
    private const string AuthorizedPartyKey = "AuthorizedParty";
    private const string AzpClaimType = "azp";

    public void Configure(JwtBearerOptions options)
    {
        configuration.GetSection(ConfigurationSectionName).Bind(options);

        // RFC 9068 / OAuth 2.0: `azp` is the client the access token was minted for.
        // Requiring it to match the front-end's client id stops tokens issued to other
        // clients of the realm from being replayed against this API.
        string[] authorizedParties = AuthorizedParties();
        if (authorizedParties.Length == 0)
        {
            return;
        }

        options.Events ??= new JwtBearerEvents();

        Func<TokenValidatedContext, Task>? originalOnTokenValidated = options.Events.OnTokenValidated;

        options.Events.OnTokenValidated = async context =>
        {
            if (originalOnTokenValidated is not null)
            {
                await originalOnTokenValidated(context);
            }

            // Fail, not throw: an exception here would surface as a 500 instead of a 401.
            if (RefusalFor(context.Principal!, authorizedParties) is { } refusal)
            {
                context.Fail(refusal);
            }
        };
    }

    public void Configure(string? name, JwtBearerOptions options)
    {
        Configure(options);
    }

    /// <summary>
    /// The clients whose tokens this host accepts. The Console host takes only its own client, whatever the configuration
    /// says elsewhere; the public hosts take the storefront and Studio (each endpoint then accepts only its own app) and
    /// never the Console's.
    /// </summary>
    private string[] AuthorizedParties()
    {
        if (host.IsConsole)
        {
            return [configuration["Authentication:Clients:Console"] is { Length: > 0 } console ? console : AppClients.Console];
        }

        string? storefront = configuration.GetSection(ConfigurationSectionName)[AuthorizedPartyKey];
        if (string.IsNullOrWhiteSpace(storefront))
        {
            return [];
        }

        return [storefront, configuration["Authentication:Clients:Studio"] is { Length: > 0 } studio ? studio : AppClients.Studio];
    }

    private static string? RefusalFor(ClaimsPrincipal principal, string[] authorizedParties)
    {
        Claim? azpClaim = principal.FindFirst(AzpClaimType);
        if (azpClaim is null)
        {
            return "The access token is missing the authorized party (azp) claim.";
        }

        string[] azpValues = azpClaim.Value.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return azpValues.Intersect(authorizedParties, StringComparer.Ordinal).Any()
            ? null
            : "The access token was not issued for an Evently client.";
    }
}
