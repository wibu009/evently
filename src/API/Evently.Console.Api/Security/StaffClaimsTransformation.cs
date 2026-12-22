using System.Security.Claims;
using System.Text.Json;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication;

namespace Evently.Console.Api.Security;

/// <summary>
/// Turns a token of the staff realm into a staff principal. Staff are not marketplace users, so nothing is looked up in the
/// marketplace database: the id is the realm's own subject and the one permission comes from the realm role.
/// </summary>
internal sealed class StaffClaimsTransformation : IClaimsTransformation
{
    public const string StaffRole = "administrator";

    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true || principal.HasClaim(c => c.Type == CustomClaims.Permission))
        {
            return Task.FromResult(principal);
        }

        string? subject = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue(CustomClaims.Sub);
        if (!Guid.TryParse(subject, out Guid staffId) || !HasStaffRole(principal))
        {
            return Task.FromResult(principal);
        }

        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim(CustomClaims.Permission, PlatformPermissions.Administer));
        if (!principal.HasClaim(c => c.Type == CustomClaims.Sub))
        {
            identity.AddClaim(new Claim(CustomClaims.Sub, staffId.ToString()));
        }

        principal.AddIdentity(identity);

        return Task.FromResult(principal);
    }

    /// <summary>Keycloak puts realm roles in <c>realm_access.roles</c>. Anything unreadable means no role.</summary>
    internal static bool HasStaffRole(ClaimsPrincipal principal)
    {
        if (principal.FindFirstValue("realm_access") is not { Length: > 0 } realmAccess)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(realmAccess);

            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("roles", out JsonElement roles) &&
                   roles.ValueKind == JsonValueKind.Array &&
                   roles.EnumerateArray().Any(r => r.ValueKind == JsonValueKind.String && r.GetString() == StaffRole);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
