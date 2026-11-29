using System.Security.Claims;
using Evently.Common.Application.Exceptions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Evently.Common.Infrastructure.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            throw new ArgumentNullException(nameof(principal), "ClaimsPrincipal is null");
        }

        string? userId = principal.FindFirstValue(CustomClaims.Sub);
        if (userId is null)
        {
            throw new InvalidOperationException("User ID claim is missing");
        }

        return Guid.TryParse(userId, out Guid parsedUserId)
            ? parsedUserId
            : throw new FormatException("User ID claim is not a valid GUID");
    }
    
    public static string GetIdentityId(this ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            throw new ArgumentNullException(nameof(principal), "ClaimsPrincipal is null");
        }

        string? identityId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return identityId ?? throw new InvalidOperationException("Identity ID claim is missing");
    }

    /// <summary>
    /// Reads a claim by its name in the access token (<c>acr</c>, <c>email</c>, <c>given_name</c>…).
    /// JwtBearer renames well-known JWT claims on the way in (<c>acr</c> becomes
    /// <c>http://schemas.microsoft.com/claims/authnclassreference</c>, <c>email</c> becomes
    /// <see cref="ClaimTypes.Email"/>), so looking a claim up by its JWT name alone silently finds nothing.
    /// This checks the JWT name first and then the name the inbound claim map gives it.
    /// </summary>
    public static string? FindTokenClaim(this ClaimsPrincipal? principal, string jwtClaimName)
    {
        if (principal is null)
        {
            return null;
        }

        return principal.FindFirstValue(jwtClaimName)
               ?? (JsonWebTokenHandler.DefaultInboundClaimTypeMap.TryGetValue(jwtClaimName, out string? mapped)
                   ? principal.FindFirstValue(mapped)
                   : null);
    }

    public static HashSet<string> GetPermissions(this ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            throw new ArgumentNullException(nameof(principal), "ClaimsPrincipal is null");
        }

        IEnumerable<Claim>? permissionClaims = principal.FindAll(CustomClaims.Permission);
        return permissionClaims != null
            ? permissionClaims.Select(c => c.Value).ToHashSet()
            : throw new InvalidOperationException("User permission claims are missing");
    }
}
