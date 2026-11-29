using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Infrastructure.Organizations;

internal sealed class OrganizationAccessReader(IDbConnectionFactory dbConnectionFactory) : IOrganizationAccessReader
{
    public Task<OrganizationRoleGrant?> ForOrganizationAsync(Guid actorId, Guid organizationId, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT m.organization_id AS OrganizationId, m.role AS Role FROM ticketing.organization_members m
            WHERE m.user_id = @ActorId AND m.organization_id = @TargetId AND m.is_member
            """,
            actorId,
            organizationId,
            cancellationToken);

    public Task<OrganizationRoleGrant?> ForEventAsync(Guid actorId, Guid eventId, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT m.organization_id AS OrganizationId, m.role AS Role FROM ticketing.events e
            JOIN ticketing.organization_members m ON m.organization_id = e.organization_id
            WHERE e.id = @TargetId AND m.user_id = @ActorId AND m.is_member
            """,
            actorId,
            eventId,
            cancellationToken);

    public Task<OrganizationRoleGrant?> ForPromoCodeAsync(Guid actorId, Guid promoCodeId, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT m.organization_id AS OrganizationId, m.role AS Role FROM ticketing.promo_codes p
            JOIN ticketing.organization_members m ON m.organization_id = p.organization_id
            WHERE p.id = @TargetId AND m.user_id = @ActorId AND m.is_member
            """,
            actorId,
            promoCodeId,
            cancellationToken);

    public Task<OrganizationRoleGrant?> ForPaymentAsync(Guid actorId, Guid paymentId, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT m.organization_id AS OrganizationId, m.role AS Role FROM ticketing.payments p
            JOIN ticketing.orders o ON o.id = p.order_id
            JOIN ticketing.organization_members m ON m.organization_id = o.organization_id
            WHERE p.id = @TargetId AND m.user_id = @ActorId AND m.is_member
            """,
            actorId,
            paymentId,
            cancellationToken);

    public async Task<Guid?> OwnerOfAsync(IOrganizationRequest request, CancellationToken cancellationToken)
    {
        (string? sql, Guid id) = request switch
        {
            IOrganizationScoped scoped => ((string?)null, scoped.OrganizationId),
            IEventScoped scoped => ("SELECT organization_id FROM ticketing.events WHERE id = @Id", scoped.EventId),
            IPromoCodeScoped scoped => ("SELECT organization_id FROM ticketing.promo_codes WHERE id = @Id", scoped.PromoCodeId),
            IPaymentScoped scoped => (
                "SELECT o.organization_id FROM ticketing.payments p JOIN ticketing.orders o ON o.id = p.order_id WHERE p.id = @Id",
                scoped.PaymentId),
            _ => (null, Guid.Empty)
        };

        if (sql is null)
        {
            return id == Guid.Empty ? null : id;
        }

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    private async Task<OrganizationRoleGrant?> QueryAsync(string sql, Guid actorId, Guid targetId, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty)
        {
            return null;
        }

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        Row? row = await connection.QuerySingleOrDefaultAsync<Row>(
            new CommandDefinition(sql, new { ActorId = actorId, TargetId = targetId }, cancellationToken: cancellationToken));

        return row is null ? null : new OrganizationRoleGrant(row.OrganizationId, (OrganizationRole)row.Role);
    }

    private sealed record Row(Guid OrganizationId, int Role);
}
