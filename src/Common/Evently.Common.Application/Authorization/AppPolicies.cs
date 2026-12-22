namespace Evently.Common.Application.Authorization;

/// <summary>
/// The platform has three front doors and every endpoint belongs to exactly one of them. The server
/// enforces the split (the UIs only reflect it):
/// <list type="bullet">
/// <item><see cref="Customer"/> — Storefront: buy, hold and transfer tickets. Token issued to the
/// storefront client (<c>azp</c>) and the caller is <b>not</b> platform staff.</item>
/// <item><see cref="Organizer"/> — Studio: organizations run their own events, door and revenue.
/// Token issued to the Studio client, second factor in the session (<c>acr</c> &gt;= 2), not
/// platform staff. What the organizer may touch is then decided per organization (role in the org).</item>
/// <item><see cref="PlatformAdmin"/> — Console: Evently staff only (<see cref="PlatformPermissions.Administer"/>), Console
/// client, second factor. Satisfied only on the Console host, which trusts only the staff realm
/// (<see cref="HostSurface.Console"/>); see docs/console-isolation.md.</item>
/// </list>
/// A staff account therefore can neither buy nor scan tickets, and a storefront token can never reach
/// organizer or platform endpoints even for a user who holds the permission.
/// </summary>
public static class AppPolicies
{
    public const string Customer = "app:storefront";

    public const string Organizer = "app:studio";

    public const string PlatformAdmin = "app:console";
}

/// <summary>Default OIDC client ids (override with <c>Authentication:AuthorizedParty</c>, <c>Authentication:Clients:Studio</c>, <c>Authentication:Clients:Console</c>).</summary>
public static class AppClients
{
    public const string Storefront = "evently-public-client";

    public const string Studio = "evently-studio";

    public const string Console = "evently-console";
}

public static class PlatformPermissions
{
    /// <summary>Held only by the Administrator role (Evently staff).</summary>
    public const string Administer = "platform:administer";
}
