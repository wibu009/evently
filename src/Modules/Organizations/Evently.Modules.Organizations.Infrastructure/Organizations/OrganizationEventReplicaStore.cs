using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Modules.Organizations.Domain.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Organizations.Infrastructure.Organizations;

internal sealed class OrganizationEventReplicaConfiguration : IEntityTypeConfiguration<OrganizationEventReplica>
{
    public void Configure(EntityTypeBuilder<OrganizationEventReplica> builder)
    {
        builder.ToTable("organization_events");
        builder.HasKey(e => e.EventId);
        builder.Property(e => e.EventId).ValueGeneratedNever();
        builder.HasIndex(e => new { e.OrganizationId, e.Status });
    }
}

internal sealed class OrganizationEventReplicaStore(IDbConnectionFactory dbConnectionFactory) : IOrganizationEventReplicaStore
{
    public async Task<Guid?> UpsertAsync(
        Guid eventId,
        Guid? organizationId,
        int status,
        DateTime? startAtUtc,
        DateTime? endAtUtc,
        DateTime changedAtUtc,
        CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        if (organizationId is { } orgId && startAtUtc is { } start)
        {
            const string upsertSql =
                """
                INSERT INTO organizations.organization_events (event_id, organization_id, status, start_at_utc, end_at_utc, changed_at_utc)
                VALUES (@EventId, @OrganizationId, @Status, @StartAtUtc, @EndAtUtc, @ChangedAtUtc)
                ON CONFLICT (event_id) DO UPDATE
                SET organization_id = EXCLUDED.organization_id,
                    status = EXCLUDED.status,
                    start_at_utc = EXCLUDED.start_at_utc,
                    end_at_utc = EXCLUDED.end_at_utc,
                    changed_at_utc = EXCLUDED.changed_at_utc
                WHERE organizations.organization_events.changed_at_utc <= EXCLUDED.changed_at_utc;
                """;

            await connection.ExecuteAsync(new CommandDefinition(
                upsertSql,
                new
                {
                    EventId = eventId,
                    OrganizationId = orgId,
                    Status = status,
                    StartAtUtc = start,
                    EndAtUtc = endAtUtc,
                    ChangedAtUtc = changedAtUtc
                },
                cancellationToken: cancellationToken));

            return orgId;
        }

        const string updateSql =
            """
            UPDATE organizations.organization_events
            SET status = CASE WHEN @Status >= 0 THEN @Status ELSE status END,
                start_at_utc = COALESCE(@StartAtUtc, start_at_utc),
                end_at_utc = CASE WHEN @UpdateDates THEN @EndAtUtc ELSE end_at_utc END,
                changed_at_utc = @ChangedAtUtc
            WHERE event_id = @EventId AND changed_at_utc <= @ChangedAtUtc
            RETURNING organization_id;
            """;

        return await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            updateSql,
            new
            {
                EventId = eventId,
                Status = status,
                StartAtUtc = startAtUtc,
                EndAtUtc = endAtUtc,
                UpdateDates = startAtUtc.HasValue,
                ChangedAtUtc = changedAtUtc
            },
            cancellationToken: cancellationToken));
    }
}
