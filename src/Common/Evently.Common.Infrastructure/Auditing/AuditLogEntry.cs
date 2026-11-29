namespace Evently.Common.Infrastructure.Auditing;

/// <summary>Row of a module's <c>audit_log</c> table (written with Dapper, mapped for migrations only).</summary>
public sealed class AuditLogEntry
{
    public Guid Id { get; init; }

    public Guid? OrganizationId { get; init; }

    public Guid ActorId { get; init; }

    public string Action { get; init; }

    public Guid? TargetId { get; init; }

    public int Outcome { get; init; }

    public string? Detail { get; init; }

    public DateTime OccurredAtUtc { get; init; }
}
