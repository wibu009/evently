using System.Data.Common;
using Dapper;
using Evently.Common.Application.Auditing;
using Evently.Common.Application.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Common.Infrastructure.Auditing;

internal sealed class AuditLog(IDbConnectionFactory dbConnectionFactory, string schema) : IAuditLog
{
    // The schema is one of the modules' own constants (AddAuditLog refuses anything else than a plain identifier).
    private readonly string _insertSql =
        $"""
         INSERT INTO {schema}.audit_log (id, organization_id, actor_id, action, target_id, outcome, detail, occurred_at_utc)
         VALUES (@Id, @OrganizationId, @ActorId, @Action, @TargetId, @Outcome, @Detail, @OccurredAtUtc)
         """;

    private readonly string _selectSql =
        $"""
         SELECT
             id AS {nameof(AuditEntryResponse.Id)},
             actor_id AS {nameof(AuditEntryResponse.ActorId)},
             action AS {nameof(AuditEntryResponse.Action)},
             target_id AS {nameof(AuditEntryResponse.TargetId)},
             CASE outcome WHEN 1 THEN 'Denied' WHEN 2 THEN 'Failed' ELSE 'Succeeded' END AS {nameof(AuditEntryResponse.Outcome)},
             detail AS {nameof(AuditEntryResponse.Detail)},
             occurred_at_utc AS {nameof(AuditEntryResponse.OccurredAtUtc)}
         FROM {schema}.audit_log
         WHERE organization_id = @OrganizationId
         ORDER BY occurred_at_utc DESC
         LIMIT @Limit
         """;

    public async Task RecordAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            _insertSql,
            new
            {
                Id = Guid.CreateVersion7(),
                entry.OrganizationId,
                entry.ActorId,
                Action = entry.Action.Length > 100 ? entry.Action[..100] : entry.Action,
                entry.TargetId,
                Outcome = (int)entry.Outcome,
                Detail = entry.Detail is { Length: > 500 } ? entry.Detail[..500] : entry.Detail,
                entry.OccurredAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<AuditEntryResponse>> ForOrganizationAsync(
        Guid organizationId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<AuditEntryResponse> rows = await connection.QueryAsync<AuditEntryResponse>(
            new CommandDefinition(_selectSql, new { OrganizationId = organizationId, Limit = Math.Clamp(limit, 1, 500) }, cancellationToken: cancellationToken));

        return rows.AsList();
    }
}

public static class AuditLogServiceCollectionExtensions
{
    /// <summary>Registers the audit log of one module, stored in <paramref name="schema"/>.audit_log.</summary>
    public static IServiceCollection AddAuditLog(this IServiceCollection services, string key, string schema)
    {
        // An identifier cannot be a SQL parameter, so it is checked here instead.
        if (string.IsNullOrEmpty(schema) || !schema.All(c => char.IsAsciiLetterLower(c) || c == '_'))
        {
            throw new ArgumentException("The schema must be a plain lower-case identifier.", nameof(schema));
        }

        return services.AddKeyedScoped<IAuditLog>(key, (sp, _) => new AuditLog(sp.GetRequiredService<IDbConnectionFactory>(), schema));
    }
}
