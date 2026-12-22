using Evently.Common.Application.Messaging;

namespace Evently.Modules.Organizations.Application.Organizations.GetPlatformOrganizations;

/// <param name="Status">Optional filter: Unverified, Verified or Suspended.</param>
/// <param name="Search">Optional name/handle search.</param>
public sealed record GetPlatformOrganizationsQuery(string? Status, string? Search) : IQuery<IReadOnlyList<PlatformOrganizationResponse>>;

public sealed record PlatformOrganizationResponse(
    Guid Id,
    string Name,
    string Slug,
    string Status,
    string? StatusReason,
    DateTime CreatedAtUtc,
    int Members,
    int Events,
    int LiveEvents,
    DateTime? VerificationRequestedAtUtc = null,
    string? VerificationRequestNote = null);
