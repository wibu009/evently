using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;

namespace Evently.Common.Infrastructure.Authorization;

public enum ClientApp
{
    Storefront,
    Studio,
    Console
}

/// <summary>The access token must come from <see cref="App"/>, and the caller must (Console) or must not (others) be staff.</summary>
internal sealed record ClientAppRequirement(ClientApp App) : IAuthorizationRequirement;

/// <summary>
/// Checks the token's authorized party (<c>azp</c>) and the platform-staff marker. Only the client check
/// can be relaxed, and only explicitly (<c>Authentication:EnforceClientApps=false</c>, used by test hosts
/// that mint tokens for a single test client), and never on the Console host; the staff rule always applies.
/// Staff endpoints are satisfied only on the Console host and marketplace endpoints only outside it, so an endpoint mapped
/// on the wrong host stays closed.
/// </summary>
internal sealed class ClientAppAuthorizationHandler(IConfiguration configuration, HostIdentity host)
    : AuthorizationHandler<ClientAppRequirement>
{
    private readonly bool _isEnforced = host.IsConsole || configuration.GetValue("Authentication:EnforceClientApps", defaultValue: true);

    private readonly Dictionary<ClientApp, string> _clientIds = new()
    {
        [ClientApp.Storefront] = Configured(configuration, "Authentication:AuthorizedParty", AppClients.Storefront),
        [ClientApp.Studio] = Configured(configuration, "Authentication:Clients:Studio", AppClients.Studio),
        [ClientApp.Console] = Configured(configuration, "Authentication:Clients:Console", AppClients.Console)
    };

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ClientAppRequirement requirement)
    {
        if (host.IsConsole != (requirement.App == ClientApp.Console))
        {
            return Task.CompletedTask;
        }

        bool fromApp = !_isEnforced || IssuedTo(context.User, _clientIds[requirement.App]);
        bool isStaff = IsPlatformStaff(context.User);
        bool staffRuleHolds = requirement.App == ClientApp.Console ? isStaff : !isStaff;

        if (fromApp && staffRuleHolds)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }

    internal static bool IsPlatformStaff(ClaimsPrincipal user) =>
        user.HasClaim(CustomClaims.Permission, PlatformPermissions.Administer);

    internal static bool IssuedTo(ClaimsPrincipal user, string clientId) =>
        user.FindTokenClaim("azp")?
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(clientId, StringComparer.Ordinal) == true;

    internal static string Configured(IConfiguration configuration, string key, string fallback) =>
        configuration[key] is { Length: > 0 } value ? value : fallback;
}
