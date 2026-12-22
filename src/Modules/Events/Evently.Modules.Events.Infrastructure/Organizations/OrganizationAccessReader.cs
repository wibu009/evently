using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Infrastructure.Organizations;

/// <summary>One indexed lookup per organizer request: the caller's role in the organization that owns the target.</summary>
internal sealed class OrganizationAccessReader(IDbConnectionFactory dbConnectionFactory) : IOrganizationAccessReader
{
    private const string Select =
        """
        SELECT o.id AS OrganizationId, m.role AS Role, o.status AS Status
        FROM events.organizations o
        JOIN events.organization_members m ON m.organization_id = o.id AND m.user_id = @ActorId AND m.is_member = TRUE
        """;

    public Task<OrganizationAccessGrant?> ForOrganizationAsync(Guid actorId, Guid organizationId, CancellationToken cancellationToken = default) =>
        QueryAsync($"{Select} WHERE o.id = @Id", actorId, organizationId, cancellationToken);

    public Task<OrganizationAccessGrant?> ForEventAsync(Guid actorId, Guid eventId, CancellationToken cancellationToken = default) =>
        QueryAsync($"{Select} JOIN events.events e ON e.organization_id = o.id WHERE e.id = @Id", actorId, eventId, cancellationToken);

    public Task<OrganizationAccessGrant?> ForTicketTypeAsync(Guid actorId, Guid ticketTypeId, CancellationToken cancellationToken = default) =>
        QueryAsync(
            $"{Select} JOIN events.events e ON e.organization_id = o.id JOIN events.ticket_types tt ON tt.event_id = e.id WHERE tt.id = @Id",
            actorId,
            ticketTypeId,
            cancellationToken);

    public Task<Guid?> OwnerOfEventAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        OwnerAsync("SELECT organization_id FROM events.events WHERE id = @Id", eventId, cancellationToken);

    public Task<Guid?> OwnerOfTicketTypeAsync(Guid ticketTypeId, CancellationToken cancellationToken = default) =>
        OwnerAsync(
            "SELECT e.organization_id FROM events.ticket_types tt JOIN events.events e ON e.id = tt.event_id WHERE tt.id = @Id",
            ticketTypeId,
            cancellationToken);

    private async Task<Guid?> OwnerAsync(string sql, Guid id, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    private async Task<OrganizationAccessGrant?> QueryAsync(string sql, Guid actorId, Guid id, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        AccessRow? row = await connection.QuerySingleOrDefaultAsync<AccessRow>(
            new CommandDefinition(sql, new { ActorId = actorId, Id = id }, cancellationToken: cancellationToken));

        return row is null ? null : new OrganizationAccessGrant(row.OrganizationId, (OrganizationRole)row.Role, (OrganizationStatus)row.Status);
    }

    private sealed record AccessRow(Guid OrganizationId, int Role, int Status);
}
