using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Infrastructure.Organizations;

internal sealed class OrganizationSalesSnapshotReader(IDbConnectionFactory dbConnectionFactory) : IOrganizationSalesSnapshotReader
{
    // status 1 = Published, 2 = Completed. An event is "live" until it ends (or starts, when it has no end).
    // A completed paid event ran to the end with paid tiers: canceled and taken-down events never count.
    private const string OrganizationColumns =
        """
        o.id AS OrganizationId,
        o.status AS Status,
        (o.seller_legal_name IS NOT NULL AND o.seller_agreement_version = @AgreementVersion) AS SellerReady,
        o.verification_requested_at_utc AS VerificationRequestedAtUtc,
        o.seller_country_code AS SellerCountryCode,
        (SELECT COUNT(*) FROM events.events done
         WHERE done.organization_id = o.id AND done.status IN (1, 2)
           AND COALESCE(done.end_at_utc, done.start_at_utc) <= now()
           AND EXISTS (SELECT 1 FROM events.ticket_types tt WHERE tt.event_id = done.id AND tt.price > 0))::int AS CompletedPaidEvents
        """;

    public async Task<OrganizationSalesSnapshot?> ForEventAsync(Guid eventId, CancellationToken cancellationToken)
    {
        const string sql =
            $"""
             SELECT
                 {OrganizationColumns},
                 (SELECT COUNT(*) FROM events.events other
                  WHERE other.organization_id = o.id AND other.id <> e.id AND other.status = 1
                    AND COALESCE(other.end_at_utc, other.start_at_utc) > now())::int AS OtherLiveEvents,
                 COALESCE((SELECT SUM(tt.price * tt.quantity) FROM events.ticket_types tt WHERE tt.event_id = e.id AND tt.price > 0), 0)::numeric(20, 2) AS EventPaidValue,
                 (SELECT tt.currency FROM events.ticket_types tt WHERE tt.event_id = e.id AND tt.price > 0 ORDER BY tt.price DESC LIMIT 1) AS EventCurrency,
                 EXISTS (SELECT 1 FROM events.ticket_types tt WHERE tt.event_id = e.id AND tt.price > 0) AS EventHasPaidTiers,
                 COALESCE((SELECT MAX(tt.price) FROM events.ticket_types tt WHERE tt.event_id = e.id), 0) AS MaxTicketPrice
             FROM events.events e
             JOIN events.organizations o ON o.id = e.organization_id
             WHERE e.id = @Id
             """;

        return await ReadAsync(sql, eventId, cancellationToken);
    }

    public async Task<OrganizationSalesSnapshot?> ForOrganizationAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        const string sql =
            $"""
             SELECT
                 {OrganizationColumns},
                 (SELECT COUNT(*) FROM events.events other
                  WHERE other.organization_id = o.id AND other.status = 1
                    AND COALESCE(other.end_at_utc, other.start_at_utc) > now())::int AS OtherLiveEvents,
                 0::numeric AS EventPaidValue,
                 NULL::text AS EventCurrency,
                 false AS EventHasPaidTiers,
                 0::numeric AS MaxTicketPrice
             FROM events.organizations o
             WHERE o.id = @Id
             """;

        return await ReadAsync(sql, organizationId, cancellationToken);
    }

    private async Task<OrganizationSalesSnapshot?> ReadAsync(string sql, Guid id, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        Row? row = await connection.QuerySingleOrDefaultAsync<Row>(
            new CommandDefinition(sql, new { Id = id, AgreementVersion = SellerAgreement.CurrentVersion }, cancellationToken: cancellationToken));

        return row is null
            ? null
            : new OrganizationSalesSnapshot(
                row.OrganizationId,
                (OrganizationStatus)row.Status,
                row.OtherLiveEvents,
                row.EventPaidValue,
                row.EventCurrency,
                row.CompletedPaidEvents,
                row.SellerReady,
                row.EventHasPaidTiers,
                row.MaxTicketPrice,
                row.VerificationRequestedAtUtc,
                row.SellerCountryCode);
    }

    private sealed record Row(
        Guid OrganizationId,
        int Status,
        bool SellerReady,
        DateTime? VerificationRequestedAtUtc,
        string? SellerCountryCode,
        int CompletedPaidEvents,
        int OtherLiveEvents,
        decimal EventPaidValue,
        string? EventCurrency,
        bool EventHasPaidTiers,
        decimal MaxTicketPrice);
}
