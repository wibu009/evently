using System.Text.RegularExpressions;
using Evently.Common.Domain;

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

    public static Result<SellerProfile> Create(
        SellerEntityType entityType,
        string legalName,
        string countryCode,
        string? taxId,
        string address,
        string billingEmail,
        bool vatRegistered)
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

        return new SellerProfile
        {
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

/// <summary>The marketplace terms every seller accepts before taking payments. Bump the version when the text changes.</summary>
public static class SellerAgreement
{
    /// <summary>Sellers who accepted an older version must accept again before selling paid tickets.</summary>
    public const string CurrentVersion = "2026-11-29";
}
