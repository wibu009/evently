using System.Text.Json;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Domain.Organizations;

/// <summary>
/// One acceptance of the seller agreement, kept forever (append-only, enforced by the database): which version and
/// exact text (SHA-256), who accepted, when, from which address and client, and the seller identity it bound.
/// </summary>
public sealed class SellerAgreementAcceptance
{
    private SellerAgreementAcceptance()
    {
    }

    public Guid Id { get; private init; }

    public Guid OrganizationId { get; private init; }

    public string Version { get; private init; } = string.Empty;

    public string AgreementTextSha256 { get; private init; } = string.Empty;

    public Guid AcceptedBy { get; private init; }

    public DateTime AcceptedAtUtc { get; private init; }

    public string? ClientIp { get; private init; }

    public string? UserAgent { get; private init; }

    /// <summary>The seller's legal identity at the moment of acceptance (JSON).</summary>
    public string SellerSnapshot { get; private init; } = string.Empty;

    internal static SellerAgreementAcceptance Record(Guid organizationId, SellerProfile seller, Guid acceptedBy, string? clientIp, string? userAgent, DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            Version = SellerAgreement.CurrentVersion,
            AgreementTextSha256 = SellerAgreement.TextSha256,
            AcceptedBy = acceptedBy,
            AcceptedAtUtc = utcNow,
            ClientIp = Truncate(clientIp, 64),
            UserAgent = Truncate(userAgent, 400),
            SellerSnapshot = JsonSerializer.Serialize(new
            {
                EntityType = seller.EntityType.ToString(),
                seller.LegalName,
                seller.CountryCode,
                seller.TaxId,
                seller.Address,
                seller.BillingEmail,
                seller.VatRegistered,
                seller.TimeZone
            })
        };

    private static string? Truncate(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Length > max ? value[..max] : value;
    }
}
