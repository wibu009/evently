using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Modules.Payments.Application.Abstractions.Organizations;

namespace Evently.Modules.Payments.Infrastructure.Organizations;

internal sealed class SellerStore(IDbConnectionFactory dbConnectionFactory) : ISellerStore
{
    private const string Columns =
        """
        organization_id AS OrganizationId, organization_name AS OrganizationName, entity_type AS EntityType,
        legal_name AS LegalName, country_code AS CountryCode, tax_id AS TaxId, address AS Address,
        billing_email AS BillingEmail, vat_registered AS VatRegistered,
        accepted_agreement_version AS AcceptedAgreementVersion, time_zone AS TimeZone
        """;

    public async Task ApplyAsync(SellerSnapshot seller, DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO payments.sellers (organization_id, organization_name, entity_type, legal_name, country_code, tax_id,
                                          address, billing_email, vat_registered, accepted_agreement_version, time_zone, changed_at_utc)
            VALUES (@OrganizationId, @OrganizationName, @EntityType, @LegalName, @CountryCode, @TaxId,
                    @Address, @BillingEmail, @VatRegistered, @AcceptedAgreementVersion, @TimeZone, @ChangedAtUtc)
            ON CONFLICT (organization_id) DO UPDATE
            SET organization_name = EXCLUDED.organization_name, entity_type = EXCLUDED.entity_type,
                legal_name = EXCLUDED.legal_name, country_code = EXCLUDED.country_code, tax_id = EXCLUDED.tax_id,
                address = EXCLUDED.address, billing_email = EXCLUDED.billing_email, vat_registered = EXCLUDED.vat_registered,
                accepted_agreement_version = EXCLUDED.accepted_agreement_version, time_zone = EXCLUDED.time_zone,
                changed_at_utc = EXCLUDED.changed_at_utc
            WHERE payments.sellers.changed_at_utc < EXCLUDED.changed_at_utc
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                seller.OrganizationId,
                seller.OrganizationName,
                seller.EntityType,
                seller.LegalName,
                seller.CountryCode,
                seller.TaxId,
                seller.Address,
                seller.BillingEmail,
                seller.VatRegistered,
                seller.AcceptedAgreementVersion,
                seller.TimeZone,
                ChangedAtUtc = changedAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task<SellerSnapshot?> GetAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<SellerSnapshot>(new CommandDefinition(
            $"SELECT {Columns} FROM payments.sellers WHERE organization_id = @OrganizationId",
            new { OrganizationId = organizationId },
            cancellationToken: cancellationToken));
    }
}
