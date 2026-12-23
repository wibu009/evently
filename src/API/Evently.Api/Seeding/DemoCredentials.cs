namespace Evently.Api.Seeding;

/// <summary>
/// Credentials of the development sample accounts. They are public (this repository is), so they protect nothing: the
/// accounts are created only in Development and only when <see cref="SampleDataFlags"/> allows it. Marketplace accounts live
/// in the realm <c>evently</c>, staff accounts in <c>evently-staff</c>; no account exists in both.
/// </summary>
internal static class DemoCredentials
{
#pragma warning disable S2068 // Public on purpose, see the summary: sample accounts exist in Development only.
    public const string DemoPassword = "Evently123!";
#pragma warning restore S2068

    public const string OrganizerEmail = "organizer@evently.local";
    public const string MemberEmail = "member@evently.local";
    public const string PromoterEmail = "promoter@evently.local";

    /// <summary>Evently staff (Console), created by the Console host.</summary>
    public const string StaffEmail = "admin@evently.local";

    // Accounts for AI agents doing local development, separate from the human developer's own. Studio and Console always
    // ask for a second factor, so these two come with a fixed authenticator secret (development only: it lives in the
    // repository, so it protects nothing). Keycloak derives the TOTP key from the UTF-8 bytes of this text; computing a
    // code needs no authenticator app.
    public const string AiOrganizerEmail = "ai.organizer@evently.local";
    public const string AiAdminEmail = "ai.admin@evently.local";
#pragma warning disable S6418 // Public on purpose, see above.
    public const string AiOtpSecret = "UrlA1kjfYPkVbOLfl3T1";
#pragma warning restore S6418
}
