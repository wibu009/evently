using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Infrastructure.Organizations;

internal sealed class SellerStore(IDbConnectionFactory dbConnectionFactory) : ISellerStore
{
    public async Task ApplyAsync(SellerSnapshot seller, DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO ticketing.sellers (organization_id, organization_name, entity_type, legal_name, country_code, tax_id,
                                           address, billing_email, vat_registered, can_sell_paid_tickets, changed_at_utc)
            VALUES (@OrganizationId, @OrganizationName, @EntityType, @LegalName, @CountryCode, @TaxId,
                    @Address, @BillingEmail, @VatRegistered, @CanSellPaidTickets, @ChangedAtUtc)
            ON CONFLICT (organization_id) DO UPDATE
            SET organization_name = EXCLUDED.organization_name, entity_type = EXCLUDED.entity_type,
                legal_name = EXCLUDED.legal_name, country_code = EXCLUDED.country_code, tax_id = EXCLUDED.tax_id,
                address = EXCLUDED.address, billing_email = EXCLUDED.billing_email, vat_registered = EXCLUDED.vat_registered,
                can_sell_paid_tickets = EXCLUDED.can_sell_paid_tickets, changed_at_utc = EXCLUDED.changed_at_utc
            WHERE ticketing.sellers.changed_at_utc < EXCLUDED.changed_at_utc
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
                seller.CanSellPaidTickets,
                ChangedAtUtc = changedAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task<bool> CanSellPaidTicketsAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT EXISTS (SELECT 1 FROM ticketing.sellers WHERE organization_id = @OrganizationId AND can_sell_paid_tickets)";

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(sql, new { OrganizationId = organizationId }, cancellationToken: cancellationToken));
    }
}
