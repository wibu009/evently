using System.Text.Json;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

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

    /// <summary>IANA zone Evently's own fee statements are cut in (the platform company is in Vietnam).</summary>
    public string TimeZone { get; init; } = "Asia/Ho_Chi_Minh";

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

/// <summary>Who sold an order and who ran the marketplace, frozen on the order when it was placed.</summary>
public sealed record DocumentParties(PartyResponse? Seller, PartyResponse Marketplace, string TimeZone, DateTime FrozenAtUtc)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string Freeze(SellerSnapshot? seller, PlatformEntityOptions platform, DateTime utcNow) =>
        JsonSerializer.Serialize(
            new DocumentParties(seller is null ? null : ToParty(seller), platform.ToParty(), seller?.TimeZone ?? "UTC", utcNow),
            Json);

    public static DocumentParties? Parse(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<DocumentParties>(json, Json);

    public static PartyResponse ToParty(SellerSnapshot s) =>
        new(s.LegalName, s.OrganizationName, s.CountryCode, s.TaxId, s.Address, s.BillingEmail, s.EntityType == 1 ? "Business" : "Individual", s.VatRegistered);
}

/// <summary>Statement periods are calendar months and years in the legal entity's own time zone, stored as UTC bounds.</summary>
public static class StatementPeriod
{
    public static TimeZoneInfo Zone(string? timeZone) =>
        !string.IsNullOrWhiteSpace(timeZone) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out TimeZoneInfo? zone) ? zone : TimeZoneInfo.Utc;

    /// <summary>The whole year, or one month when <paramref name="month"/> is set, as [from, to) in UTC.</summary>
    public static (DateTime FromUtc, DateTime ToUtc) Of(int year, int? month, TimeZoneInfo zone)
    {
        int y = Math.Clamp(year, 2000, 2100);
        DateTime localStart = month is >= 1 and <= 12
            ? new DateTime(y, month.Value, 1, 0, 0, 0, DateTimeKind.Unspecified)
            : new DateTime(y, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        DateTime localEnd = month is >= 1 and <= 12 ? localStart.AddMonths(1) : localStart.AddYears(1);

        return (TimeZoneInfo.ConvertTimeToUtc(localStart, zone), TimeZoneInfo.ConvertTimeToUtc(localEnd, zone));
    }

    /// <summary>PostgreSQL time zone name for <c>AT TIME ZONE</c> (IANA ids work on both sides).</summary>
    public static string SqlName(TimeZoneInfo zone) => zone == TimeZoneInfo.Utc ? "UTC" : zone.Id;
}

internal sealed record SellerRow(
    string OrganizationName,
    int EntityType,
    string LegalName,
    string CountryCode,
    string? TaxId,
    string Address,
    string BillingEmail,
    bool VatRegistered,
    string TimeZone)
{
    internal const string Columns =
        """
        s.organization_name AS OrganizationName, s.entity_type AS EntityType, s.legal_name AS LegalName,
        s.country_code AS CountryCode, s.tax_id AS TaxId, s.address AS Address, s.billing_email AS BillingEmail,
        s.vat_registered AS VatRegistered, s.time_zone AS TimeZone
        """;

    public PartyResponse ToParty() =>
        new(LegalName, OrganizationName, CountryCode, TaxId, Address, BillingEmail, EntityType == 1 ? "Business" : "Individual", VatRegistered);
}
