namespace Evently.Modules.Ticketing.Domain.Organizations;

/// <summary>
/// Replica of an organization's seller of record (Events module): who legally sells its tickets. Printed on fan
/// receipts and statements. Paid sales require a legal seller whose <see cref="AcceptedAgreementVersion"/> is the
/// current version, compared live at every sale.
/// </summary>
public sealed class SellerReplica
{
    // Materialized by EF Core only; rows are written by the seller store.
    public Guid OrganizationId { get; private set; }

    /// <summary>Public name of the organization (the brand fans know).</summary>
    public string OrganizationName { get; private set; }

    /// <summary>0 = individual, 1 = business.</summary>
    public int EntityType { get; private set; }

    public string LegalName { get; private set; }

    public string CountryCode { get; private set; }

    public string? TaxId { get; private set; }

    public string Address { get; private set; }

    public string BillingEmail { get; private set; }

    public bool VatRegistered { get; private set; }

    public string? AcceptedAgreementVersion { get; private set; }

    /// <summary>IANA zone the seller's statements are cut in.</summary>
    public string TimeZone { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }
}
