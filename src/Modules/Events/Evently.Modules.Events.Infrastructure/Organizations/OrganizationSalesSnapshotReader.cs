using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Infrastructure.Organizations;

internal sealed class OrganizationSalesSnapshotReader(IDbConnectionFactory dbConnectionFactory) : IOrganizationSalesSnapshotReader
{
    public async Task<OrganizationSalesSnapshot?> ForEventAsync(Guid eventId, CancellationToken cancellationToken)
    {
        // status 1 = Published; an event is "live" until it ends (or starts, when it has no end).
        const string sql =
            """
            SELECT
                o.status AS Status,
                (SELECT COUNT(*) FROM events.events other
                 WHERE other.organization_id = o.id AND other.id <> e.id AND other.status = 1
                   AND COALESCE(other.end_at_utc, other.start_at_utc) > now())::int AS OtherLiveEvents,
                COALESCE((SELECT SUM(tt.quantity) FROM events.ticket_types tt WHERE tt.event_id = e.id), 0) AS EventCapacity,
                (o.seller_legal_name IS NOT NULL AND o.seller_agreement_version = @AgreementVersion) AS SellerReady,
                EXISTS (SELECT 1 FROM events.ticket_types tt WHERE tt.event_id = e.id AND tt.price > 0) AS EventHasPaidTiers
            FROM events.events e
            JOIN events.organizations o ON o.id = e.organization_id
            WHERE e.id = @EventId
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        Row? row = await connection.QuerySingleOrDefaultAsync<Row>(
            new CommandDefinition(sql, new { EventId = eventId, AgreementVersion = SellerAgreement.CurrentVersion }, cancellationToken: cancellationToken));

        return row is null
            ? null
            : new OrganizationSalesSnapshot((OrganizationStatus)row.Status, row.OtherLiveEvents, row.EventCapacity, row.SellerReady, row.EventHasPaidTiers);
    }

    private sealed record Row(int Status, int OtherLiveEvents, decimal EventCapacity, bool SellerReady, bool EventHasPaidTiers);
}
