using System.Text.RegularExpressions;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Events.Domain.Organizations;

/// <summary>Whether the seller of record is a private person or a registered business.</summary>
public enum SellerEntityType
{
    Individual = 0,
    Business = 1
}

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
    public string LegalName { get; private set; }

    /// <summary>ISO 3166-1 alpha-2 country where the seller is established for tax purposes.</summary>
    public string CountryCode { get; private set; }

    /// <summary>Tax identification number (MST in Vietnam, VAT/USt-IdNr in the EU, …).</summary>
    public string? TaxId { get; private set; }

    public string Address { get; private set; }

    /// <summary>Where statements and Evently's fee invoices are sent.</summary>
    public string BillingEmail { get; private set; }

    /// <summary>The seller charges VAT/GTGT on its own sales (so receipts show tax as the seller's).</summary>
    public bool VatRegistered { get; private set; }

    /// <summary>IANA time zone the seller's statements are cut in (months start at local midnight).</summary>
    public string TimeZone { get; private set; }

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

        // Businesses always have a tax number; in Vietnam individuals need one too, because the marketplace
        // withholds and files tax on their behalf.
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

/// <summary>
/// The marketplace terms every seller accepts before taking payments. The server owns the text: Studio displays what
/// this returns, and an acceptance records the SHA-256 of exactly this text, so the evidence shows what was agreed to.
/// DRAFT: to be reviewed by counsel (Vietnam and the main seller countries) before launch.
/// </summary>
public static class SellerAgreement
{
    /// <summary>Sellers who accepted an older version must accept again before selling paid tickets.</summary>
    public const string CurrentVersion = SellerAgreementVersion.Current;

    public static readonly IReadOnlyList<SellerAgreementClause> Clauses =
    [
        new("You are the seller",
            "Tickets are sold by you, the organizer, to fans. Evently runs the marketplace and collects payment on your behalf; it is not the seller, promoter or organizer of your events. Receipts are issued in your legal name."),
        new("Your taxes and paperwork",
            "You declare and pay the taxes due on your ticket sales in every country where they arise, and you issue any invoices your local law requires. Where the law obliges Evently to withhold tax on your behalf (for example for individual sellers in Vietnam), Evently withholds it, files it and gives you a statement of what was withheld."),
        new("Your event, your responsibility",
            "Licences, permits, venue agreements, insurance, safety, age limits and accessibility are yours to arrange. You describe the event truthfully, including what each ticket tier and perk includes."),
        new("Accurate legal details",
            "The legal name, country, tax number and address you enter are true and kept up to date. Changing the legal identity requires accepting this agreement again. Evently may verify these details and may pause sales or payouts while they are missing, unverifiable or false."),
        new("Refunds and disputes",
            "You honour refunds under your stated policy and the consumer law that applies. Cancelled events are refunded to fans automatically. Chargebacks and disputes on your sales are your liability; Evently returns its fee pro rata on refunds."),
        new("Evently's fee",
            "Evently charges the published platform fee on paid tickets and invoices you for it. Your statements show every sale, refund and fee line."),
        new("Prohibited events and sanctions",
            "No unlawful events. You are not a sanctioned person and do not sell to sanctioned destinations. Evently may remove listings and suspend organizations that break these terms."),
        new("Records",
            "Evently keeps transaction records for as long as the law requires (at least 10 years for accounting records in Vietnam) and gives you statements and exports of your sales.")
    ];

    /// <summary>SHA-256 (hex) of the canonical text: version, then each clause title and body on their own lines.</summary>
    public static readonly string TextSha256 = Hash();

    private static string Hash()
    {
        System.Text.StringBuilder text = new System.Text.StringBuilder().Append(CurrentVersion).Append('\n');
        foreach (SellerAgreementClause clause in Clauses)
        {
            text.Append(clause.Title).Append('\n').Append(clause.Body).Append("\n\n");
        }

        byte[] digest = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text.ToString()));
        return Convert.ToHexStringLower(digest);
    }
}

public sealed record SellerAgreementClause(string Title, string Body);
