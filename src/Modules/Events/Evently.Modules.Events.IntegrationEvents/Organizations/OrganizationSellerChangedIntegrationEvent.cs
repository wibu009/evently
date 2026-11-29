using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.Organizations;

/// <summary>
/// The seller of record's legal details or agreement status changed. Ticketing keeps a copy so fan receipts and
/// statements carry the seller's identity, and refuses paid sales while <see cref="CanSellPaidTickets"/> is false.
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
    bool canSellPaidTickets)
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

    public bool CanSellPaidTickets { get; init; } = canSellPaidTickets;
}
