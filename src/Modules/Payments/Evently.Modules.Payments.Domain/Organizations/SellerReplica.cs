namespace Evently.Modules.Payments.Domain.Organizations;

public sealed class SellerReplica
{
    public Guid OrganizationId { get; private set; }

    public string OrganizationName { get; private set; } = string.Empty;

    public int EntityType { get; private set; }

    public string LegalName { get; private set; } = string.Empty;

    public string CountryCode { get; private set; } = string.Empty;

    public string? TaxId { get; private set; }

    public string Address { get; private set; } = string.Empty;

    public string BillingEmail { get; private set; } = string.Empty;

    public bool VatRegistered { get; private set; }

    public string? AcceptedAgreementVersion { get; private set; }

    public string TimeZone { get; private set; } = "UTC";

    public DateTime ChangedAtUtc { get; private set; }
}
