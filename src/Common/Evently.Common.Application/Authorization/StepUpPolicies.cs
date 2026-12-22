namespace Evently.Common.Application.Authorization;

/// <summary>
/// Named authorization policies resolved by the API's policy provider
/// (<c>PermissionAuthorizationPolicyProvider</c>) into step-up
/// (second-factor) requirements at runtime. Sensitive endpoints require a
/// stronger Level of Assurance than ordinary sessions: failing them returns
/// 401 with a
/// `WWW-Authenticate: Bearer error="insufficient_user_authentication"`
/// challenge so clients re-authenticate with `acr_values`.
/// </summary>
public static class StepUpPolicies
{
    /// <summary>Policy marking an endpoint as a sensitive action refund/transfer.</summary>
    public const string SensitiveAction = "step-up:loa-2";

    /// <summary>Level of Assurance sensitive actions must prove (second factor).</summary>
    public const int SensitiveActionLoa = 2;

    /// <summary>
    /// Policy for actions that move money or change who has access (payment connections, refunds, member roles, staff
    /// moderation): the second factor <b>and</b> a recent sign-in (OAuth 2.0 step-up, RFC 9470 <c>max_age</c>). A stolen but
    /// still-valid session cannot reconfigure payouts hours after the person last proved who they are.
    /// </summary>
    public const string RecentSensitiveAction = "step-up:loa-2:recent";

    /// <summary>How recent the sign-in (<c>auth_time</c>) must be for <see cref="RecentSensitiveAction"/>.</summary>
    public const int RecentAuthenticationSeconds = 900;

    /// <summary>
    /// The <c>WWW-Authenticate</c> value that tells the client which sign-in to ask the identity provider for (RFC 9470).
    /// </summary>
    public static string Challenge(int? maxAgeSeconds) =>
        "Bearer error=\"insufficient_user_authentication\", " +
        "error_description=\"A higher level of authentication is required for this operation.\", " +
        $"acr_values=\"{SensitiveActionLoa}\"{(maxAgeSeconds is { } seconds ? $", max_age=\"{seconds}\"" : string.Empty)}";
}
