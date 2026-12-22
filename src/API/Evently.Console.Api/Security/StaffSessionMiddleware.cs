using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authentication;

namespace Evently.Console.Api.Security;

/// <summary>
/// Runs on every request of a signed-in member of staff, before authorization: a locked account is turned away at once,
/// although its access token would stay valid for minutes. The lookup is not cached, and when it fails so does the request.
/// </summary>
internal sealed class StaffSessionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, StaffSecurityStore store)
    {
        ClaimsPrincipal user = context.User;
        if (user.Identity?.IsAuthenticated == true && user.HasClaim(CustomClaims.Permission, PlatformPermissions.Administer))
        {
            bool locked = await store.TouchAsync(
                user.GetUserId(),
                user.FindTokenClaim("email"),
                user.FindTokenClaim("name"),
                context.RequestAborted);
            if (locked)
            {
                await Results.Problem(
                        title: "Console.AccountLocked",
                        detail: "This staff account is locked. Ask another member of staff to unlock it.",
                        statusCode: StatusCodes.Status403Forbidden)
                    .ExecuteAsync(context);

                return;
            }
        }

        await next(context);
    }
}
