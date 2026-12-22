using System.Text.RegularExpressions;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Domain.Organizations;

/// <summary>
/// Who legally sells the tickets. Evently is the marketplace; the organization is the seller of record, so its
/// legal identity goes on every fan receipt and statement, and it answers for the taxes and permits of its events.
/// </summary>
public sealed partial class SellerProfile
{
    public const int MaxLegalNameLength = 200;
    public const int MaxAddressLength = 300;
    public const int MaxTaxIdLength = 40;
    public const int MaxEmailLength = 254;

    private SellerProfile()
    {
    }

    public SellerEntityType EntityType { get; private set; }

    /// <summary>Full legal name: the person's name as on their ID, or the registered company name.</summary>
    public string LegalName { get; private set; } = string.Empty;

    /// <summary>ISO 3166-1 alpha-2 country where the seller is established for tax purposes.</summary>
    public string CountryCode { get; private set; } = string.Empty;

    /// <summary>Tax identification number (MST in Vietnam, VAT/USt-IdNr in the EU, …).</summary>
    public string? TaxId { get; private set; }

    public string Address { get; private set; } = string.Empty;

    /// <summary>Where statements and Evently's fee invoices are sent.</summary>
    public string BillingEmail { get; private set; } = string.Empty;

    /// <summary>The seller charges VAT/GTGT on its own sales (so receipts show tax as the seller's).</summary>
    public bool VatRegistered { get; private set; }

    /// <summary>IANA time zone the seller's statements are cut in (months start at local midnight).</summary>
    public string TimeZone { get; private set; } = "UTC";

    /// <summary>Legal identity: changing any of these is an owner's decision and needs the agreement accepted again.</summary>
    public bool SameIdentityAs(SellerProfile other) =>
        EntityType == other.EntityType &&
        LegalName == other.LegalName &&
        CountryCode == other.CountryCode &&
        TaxId == other.TaxId &&
        VatRegistered == other.VatRegistered;

    /// <summary>Default reporting zone for single-zone countries; everyone else picks one (UTC otherwise).</summary>
    public static string DefaultTimeZone(string countryCode) => countryCode.ToUpperInvariant() switch
    {
        "VN" => "Asia/Ho_Chi_Minh",
        "TH" => "Asia/Bangkok",
        "SG" => "Asia/Singapore",
        "JP" => "Asia/Tokyo",
        "KR" => "Asia/Seoul",
        "PH" => "Asia/Manila",
        "DE" => "Europe/Berlin",
        "FR" => "Europe/Paris",
        "NL" => "Europe/Amsterdam",
        "IT" => "Europe/Rome",
        "ES" => "Europe/Madrid",
        "GB" => "Europe/London",
        _ => "UTC"
    };

    public static Result<SellerProfile> Create(
        SellerEntityType entityType,
        string legalName,
        string countryCode,
        string? taxId,
        string address,
        string billingEmail,
        bool vatRegistered,
        string? timeZone = null)
    {
        string name = legalName?.Trim() ?? string.Empty;
        string country = countryCode?.Trim().ToUpperInvariant() ?? string.Empty;
        string? tax = string.IsNullOrWhiteSpace(taxId) ? null : taxId.Trim();
        string street = address?.Trim() ?? string.Empty;
        string email = billingEmail?.Trim().ToLowerInvariant() ?? string.Empty;

        if (!Enum.IsDefined(entityType))
        {
            return Result.Failure<SellerProfile>(OrganizationErrors.InvalidSellerProfile("Choose individual or business."));
        }

        if (name.Length is 0 or > MaxLegalNameLength)
        {
            return Result.Failure<SellerProfile>(OrganizationErrors.InvalidSellerProfile($"Enter the legal name (at most {MaxLegalNameLength} characters)."));
        }

        if (!CountryPattern().IsMatch(country))
        {
            return Result.Failure<SellerProfile>(OrganizationErrors.InvalidSellerProfile("Choose the country the seller is established in."));
        }

        bool taxIdRequired = entityType == SellerEntityType.Business || country == "VN" || vatRegistered;
        if (tax is null && taxIdRequired)
        {
            return Result.Failure<SellerProfile>(OrganizationErrors.InvalidSellerProfile("Enter the tax identification number."));
        }

        if (tax is not null && !TaxIdPattern().IsMatch(tax))
        {
            return Result.Failure<SellerProfile>(OrganizationErrors.InvalidSellerProfile("The tax number may only contain letters, digits, spaces and - . /"));
        }

        if (street.Length is 0 or > MaxAddressLength)
        {
            return Result.Failure<SellerProfile>(OrganizationErrors.InvalidSellerProfile($"Enter the registered address (at most {MaxAddressLength} characters)."));
        }

        if (email.Length > MaxEmailLength || !EmailPattern().IsMatch(email))
        {
            return Result.Failure<SellerProfile>(OrganizationErrors.InvalidSellerProfile("Enter a valid billing email."));
        }

        string zone = string.IsNullOrWhiteSpace(timeZone) ? DefaultTimeZone(country) : timeZone.Trim();
        if (zone.Length > 64 || !TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _))
        {
            return Result.Failure<SellerProfile>(OrganizationErrors.InvalidSellerProfile("Choose a valid time zone for your statements."));
        }

        return new SellerProfile
        {
            TimeZone = zone,
            EntityType = entityType,
            LegalName = name,
            CountryCode = country,
            TaxId = tax,
            Address = street,
            BillingEmail = email,
            VatRegistered = vatRegistered
        };
    }

    [GeneratedRegex("^[A-Z]{2}$")]
    private static partial Regex CountryPattern();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9 .\-/]{1,39}$")]
    private static partial Regex TaxIdPattern();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
