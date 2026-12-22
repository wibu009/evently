using Evently.Common.Application.EventBus;

namespace Evently.Modules.Organizations.IntegrationEvents.Organizations;

/// <summary>An owner accepted the seller agreement; replicated to Events for legal evidence bundles.</summary>
public sealed class OrganizationSellerAgreementAcceptedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid acceptanceId,
    Guid organizationId,
    string version,
    string agreementTextSha256,
    Guid acceptedBy,
    DateTime acceptedAtUtc,
    string? clientIp,
    string? userAgent,
    string sellerSnapshotJson)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid AcceptanceId { get; init; } = acceptanceId;

    public Guid OrganizationId { get; init; } = organizationId;

    public string Version { get; init; } = version;

    public string AgreementTextSha256 { get; init; } = agreementTextSha256;

    public Guid AcceptedBy { get; init; } = acceptedBy;

    public DateTime AcceptedAtUtc { get; init; } = acceptedAtUtc;

    public string? ClientIp { get; init; } = clientIp;

    public string? UserAgent { get; init; } = userAgent;

    public string SellerSnapshotJson { get; init; } = sellerSnapshotJson;
}
