using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Evently.Common.Presentation.Endpoints;

/// <summary>
/// <see cref="StepUpPolicies.RecentSensitiveAction"/> for endpoints where only some requests are sensitive. When every request
/// is, put the policy on the endpoint instead.
/// </summary>
public static class RecentSignIn
{
    public static async Task<bool> IsMissingAsync(IAuthorizationService authorization, ClaimsPrincipal user) =>
        !(await authorization.AuthorizeAsync(user, StepUpPolicies.RecentSensitiveAction)).Succeeded;

    /// <summary>The same answer the policy gives, so clients handle both alike.</summary>
    public static IResult Challenge() => new ChallengeResult();

    private sealed class ChallengeResult : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            httpContext.Response.Headers.WWWAuthenticate = StepUpPolicies.Challenge(StepUpPolicies.RecentAuthenticationSeconds);

            return Task.CompletedTask;
        }
    }
}
