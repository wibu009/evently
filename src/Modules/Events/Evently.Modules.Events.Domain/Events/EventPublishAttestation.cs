using System.Security.Cryptography;
using System.Text;
using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Events;

public sealed record PublishAttestationClause(string Title, string Body);

/// <summary>
/// Server-owned legal attestation accepted each time an event is published. Captures the
/// organizer's affirmative representation of permits, copyright rights, and lawful content.
/// </summary>
public static class EventPublishAttestationPolicy
{
    public const string CurrentVersion = "2026-11-29";

    public static readonly IReadOnlyList<PublishAttestationClause> Clauses =
    [
        new("Lawful event & accurate listing",
            "You represent that this event complies with all applicable laws, public safety rules, and venue capacity limits, and that the title, description, pricing, and perks are truthful."),
        new("Permits & licences",
            "You hold every public performance permit, assembly licence, age restriction clearance, and municipal authorization required to run this event."),
        new("Intellectual property",
            "You own or hold valid licences for all event names, artist marks, photos, videos, and promotional copy uploaded to this listing."),
        new("Platform safe harbor & takedown",
            "Evently is a neutral technology provider and does not verify or endorse event content. Evently may immediately suspend or remove any listing upon receiving a credible legal notice or policy report and freeze records under legal hold.")
    ];

    public static readonly string TextSha256 = ComputeSha256();

    private static string ComputeSha256()
    {
        var sb = new StringBuilder();
        sb.Append(CurrentVersion).Append('\n');
        foreach (PublishAttestationClause clause in Clauses)
        {
            sb.Append(clause.Title).Append('\n').Append(clause.Body).Append('\n');
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexStringLower(hash);
    }
}

public sealed class EventPublishAttestation : Entity
{
    private EventPublishAttestation()
    {
    }

    public Guid Id { get; private init; }

    public Guid EventId { get; private init; }

    public Guid OrganizationId { get; private init; }

    public Guid ActorId { get; private init; }

    public string AttestationVersion { get; private init; } = string.Empty;

    public string AttestationTextSha256 { get; private init; } = string.Empty;

    public string? PermitReference { get; private init; }

    public string? ClientIp { get; private init; }

    public string? UserAgent { get; private init; }

    public DateTime AttestedAtUtc { get; private init; }

    public static Result<EventPublishAttestation> Create(
        Guid eventId,
        Guid organizationId,
        Guid actorId,
        string version,
        string? textSha256,
        string? permitReference,
        string? clientIp,
        string? userAgent,
        DateTime utcNow)
    {
        if (!string.Equals(version?.Trim(), EventPublishAttestationPolicy.CurrentVersion, StringComparison.Ordinal) ||
            !string.Equals(textSha256?.Trim(), EventPublishAttestationPolicy.TextSha256, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure<EventPublishAttestation>(EventErrors.AttestationInvalid);
        }

        string? permit = string.IsNullOrWhiteSpace(permitReference) ? null : permitReference.Trim();
        if (permit is { Length: > 120 })
        {
            permit = permit[..120];
        }

        return new EventPublishAttestation
        {
            Id = Guid.CreateVersion7(),
            EventId = eventId,
            OrganizationId = organizationId,
            ActorId = actorId,
            AttestationVersion = EventPublishAttestationPolicy.CurrentVersion,
            AttestationTextSha256 = EventPublishAttestationPolicy.TextSha256,
            PermitReference = permit,
            ClientIp = clientIp is { Length: > 64 } ? clientIp[..64] : clientIp,
            UserAgent = userAgent is { Length: > 400 } ? userAgent[..400] : userAgent,
            AttestedAtUtc = utcNow
        };
    }
}
