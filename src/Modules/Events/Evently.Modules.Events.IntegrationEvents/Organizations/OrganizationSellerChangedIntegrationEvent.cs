using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.Organizations;

/// <summary>
/// The seller of record's legal details or agreement status changed. Ticketing keeps a copy so fan receipts and
/// statements carry the seller's identity. Ticketing compares <see cref="AcceptedAgreementVersion"/> with the current
/// version itself at every sale, so a version bump stops paid sales without waiting for a new message.
/// </summary>
public sealed class OrganizationSellerChangedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid organizationId,
    string organizationName,
    int entityType,
    string legalName,
    string countryCode,
    string? taxId,
    string address,
    string billingEmail,
    bool vatRegistered,
    string? acceptedAgreementVersion,
    string timeZone)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrganizationId { get; init; } = organizationId;

    public string OrganizationName { get; init; } = organizationName;

    /// <summary>0 = individual, 1 = business.</summary>
    public int EntityType { get; init; } = entityType;

    public string LegalName { get; init; } = legalName;

    public string CountryCode { get; init; } = countryCode;

    public string? TaxId { get; init; } = taxId;

    public string Address { get; init; } = address;

    public string BillingEmail { get; init; } = billingEmail;

    public bool VatRegistered { get; init; } = vatRegistered;

    public string? AcceptedAgreementVersion { get; init; } = acceptedAgreementVersion;

    /// <summary>IANA zone the seller's statements are cut in.</summary>
    public string TimeZone { get; init; } = timeZone;
}
