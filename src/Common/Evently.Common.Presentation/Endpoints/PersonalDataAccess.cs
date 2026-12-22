using Evently.Common.Application.Authorization;
using Microsoft.AspNetCore.Builder;

namespace Evently.Common.Presentation.Endpoints;

public enum PersonalDataAccessKind
{
    /// <summary>One person's or seller's data, shown on screen.</summary>
    Reveal = 0,

    /// <summary>Data of many people, leaving the platform as a file. Needs a second member of staff.</summary>
    Export = 1
}

/// <summary>
/// Marks a staff endpoint that returns personal data in full. The Console host then demands a written reason, applies the
/// daily quota, asks for a second person's approval (exports) and records the access before the handler runs.
/// </summary>
/// <param name="Scope">What is accessed, e.g. <c>event-evidence</c>. An approval is bound to one scope and one resource.</param>
/// <param name="ResourceParameters">The route or query parameters that identify the resource. All of them are mandatory.</param>
public sealed record PersonalDataAccessMetadata(
    PersonalDataAccessKind Kind,
    string Scope,
    IReadOnlyList<string> ResourceParameters);

public static class PersonalDataAccessExtensions
{
    public static RouteHandlerBuilder RequirePersonalDataAccess(
        this RouteHandlerBuilder builder,
        PersonalDataAccessKind kind,
        string scope,
        params string[] resourceParameters) =>
        builder
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithMetadata(new PersonalDataAccessMetadata(kind, scope, resourceParameters));
}
