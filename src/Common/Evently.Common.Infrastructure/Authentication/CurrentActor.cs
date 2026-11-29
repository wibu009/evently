using Evently.Common.Application.Authentication;
using Microsoft.AspNetCore.Http;

namespace Evently.Common.Infrastructure.Authentication;

internal sealed class CurrentActor(IHttpContextAccessor httpContextAccessor) : ICurrentActor
{
    public Guid Id => httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
    public string IdentityId => httpContextAccessor.HttpContext?.User.GetIdentityId() ?? string.Empty;

    public string? VerifiedEmail
    {
        get
        {
            System.Security.Claims.ClaimsPrincipal? user = httpContextAccessor.HttpContext?.User;
            string? email = user.FindTokenClaim("email");

            return email is not null && user.FindTokenClaim("email_verified") == "true" ? email : null;
        }
    }
}
