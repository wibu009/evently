using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

namespace Evently.Common.Infrastructure.Authorization;

/// <summary>
/// OAuth 2.0 step-up authorization. The `acr` claim carries the Level of
/// Assurance (LoA) the IdP gave the session (0 = primary factor only, 1 =
/// authenticated, 2 = second factor verified, e.g. TOTP / passkey). When <paramref name="maxAgeSeconds"/> is set the
/// sign-in itself must also be recent: the `auth_time` claim may not be older than that (RFC 9470 `max_age`).
/// </summary>
internal sealed class StepUpRequirement(int minimumLoa, int? maxAgeSeconds = null) : IAuthorizationRequirement
{
    public int MinimumLoa { get; } = minimumLoa;

    public int? MaxAgeSeconds { get; } = maxAgeSeconds;
}

/// <summary>
/// Enforces <see cref="StepUpRequirement"/>. When the IdP does not signal LoA
/// (no acr claim, or a lower one) the requirement fails and
/// <see cref="StepUpAuthorizationResultHandler"/> turns it into
/// 401 + `WWW-Authenticate: Bearer error="insufficient_user_authentication"`
/// so the client can re-authenticate with a higher `acr_values` request.
///
/// Enforcement can be disabled for deployments whose IdP does not yet emit
/// `acr` (tests use that); set `Authentication:StepUp:Enforced=false`. The Console host ignores that switch.
/// </summary>
internal sealed class StepUpAuthorizationHandler(IConfiguration configuration, HostIdentity host, TimeProvider? timeProvider = null) : AuthorizationHandler<StepUpRequirement>
{
    // Tolerated difference between the identity provider's clock and ours.
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(1);

    private readonly bool _isEnforced = host.IsConsole || configuration.GetValue("Authentication:StepUp:Enforced", defaultValue: true);
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, StepUpRequirement requirement)
    {
        if (!_isEnforced || (HasRequiredLoa(context.User, requirement) && IsRecentEnough(context.User, requirement, _timeProvider.GetUtcNow())))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// True when the requirement sets no age limit, or the sign-in (`auth_time`) is within it. A missing, malformed or
    /// future-dated `auth_time` fails closed: the caller is sent to sign in again.
    /// </summary>
    public static bool IsRecentEnough(ClaimsPrincipal user, StepUpRequirement requirement, DateTimeOffset now)
    {
        if (requirement.MaxAgeSeconds is not { } maxAgeSeconds)
        {
            return true;
        }

        // Bounds keep FromUnixTimeSeconds from throwing on a nonsense value.
        if (!long.TryParse(user.FindTokenClaim("auth_time"), out long authTime) || authTime is < 0 or > 253_402_300_799)
        {
            return false;
        }

        TimeSpan age = now - DateTimeOffset.FromUnixTimeSeconds(authTime);

        return age <= TimeSpan.FromSeconds(maxAgeSeconds) && age >= -ClockSkew;
    }

    public static bool HasRequiredLoa(ClaimsPrincipal user, StepUpRequirement requirement)
    {
        // Read by JWT name or the name JwtBearer maps `acr` to; reading only "acr" never matched a real
        // token, so every LoA 2 request (Studio, Console, transfers, refunds) was challenged forever.
        return int.TryParse(user.FindTokenClaim("acr"), out int loa) && loa >= requirement.MinimumLoa;
    }
}

/// <summary>
/// Emits RFC 10005 challenge responses for failed step-up requirements:
/// 401 with `WWW-Authenticate: Bearer error="insufficient_user_authentication"`,
/// prompting web clients to re-run the authorize request with `acr_values=2`.
/// </summary>
internal sealed class StepUpAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        // Only a missing second factor is answered with a step-up challenge. Any other failure (wrong
        // app, not staff) is a plain 403: re-authenticating cannot fix it, and a challenge would send
        // the client round the sign-in forever.
        if (context.User.Identity?.IsAuthenticated == true
            && !authorizeResult.Succeeded
            && authorizeResult.AuthorizationFailure?.FailedRequirements.OfType<StepUpRequirement>().Any() == true
            && !authorizeResult.AuthorizationFailure.FailedRequirements.Any(r => r is not StepUpRequirement))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            // RFC 9470: say what the client must ask the identity provider for (`acr_values`, and `max_age` when the
            // sign-in has to be recent), so it re-authenticates instead of looping.
            int? maxAge = authorizeResult.AuthorizationFailure.FailedRequirements.OfType<StepUpRequirement>()
                .Select(r => r.MaxAgeSeconds).Where(a => a is not null).Min();
            context.Response.Headers[HeaderNames.WWWAuthenticate] = StepUpPolicies.Challenge(maxAge);

            return;
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }}


