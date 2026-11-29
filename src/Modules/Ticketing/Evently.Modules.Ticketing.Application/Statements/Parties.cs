namespace Evently.Modules.Ticketing.Application.Statements;

/// <summary>
/// Evently's own legal identity, printed on receipts (as the marketplace) and on fee statements (as the issuer).
/// Bound from <c>Ticketing:Platform</c>; production values come from configuration, never from code.
/// </summary>
public sealed class PlatformEntityOptions
{
    public string LegalName { get; init; } = string.Empty;

    public string CountryCode { get; init; } = string.Empty;

    public string? TaxId { get; init; }

    public string Address { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public PartyResponse ToParty() => new(LegalName, null, CountryCode, TaxId, Address, Email, "Business", VatRegistered: true);
}

/// <summary>A legal party on a document: the seller of record, the marketplace, or a buyer.</summary>
public sealed record PartyResponse(
    string LegalName,
    string? TradingName,
    string CountryCode,
    string? TaxId,
    string Address,
    string Email,
    string EntityType,
    bool VatRegistered);

internal sealed record SellerRow(
    string OrganizationName,
    int EntityType,
    string LegalName,
    string CountryCode,
    string? TaxId,
    string Address,
    string BillingEmail,
    bool VatRegistered)
{
    internal const string Columns =
        """
        s.organization_name AS OrganizationName, s.entity_type AS EntityType, s.legal_name AS LegalName,
        s.country_code AS CountryCode, s.tax_id AS TaxId, s.address AS Address, s.billing_email AS BillingEmail,
        s.vat_registered AS VatRegistered
        """;

    public PartyResponse ToParty() =>
        new(LegalName, OrganizationName, CountryCode, TaxId, Address, BillingEmail, EntityType == 1 ? "Business" : "Individual", VatRegistered);
}
