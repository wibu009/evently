namespace Evently.Common.Application.Auditing;

public enum AuditOutcome
{
    Succeeded,
    Denied,
    Failed
}

/// <param name="OrganizationId">Tenant the action concerned; null when it was denied before the target resolved.</param>
/// <param name="Action">What was attempted, e.g. <c>PublishEvent</c>.</param>
/// <param name="TargetId">The organization, event, tier, promo code or payment acted on.</param>
public sealed record AuditEntry(
    Guid? OrganizationId,
    Guid ActorId,
    string Action,
    Guid? TargetId,
    AuditOutcome Outcome,
    string? Detail,
    DateTime OccurredAtUtc);

public sealed record AuditEntryResponse(
    Guid Id,
    Guid ActorId,
    string Action,
    Guid? TargetId,
    string Outcome,
    string? Detail,
    DateTime OccurredAtUtc);

/// <summary>
/// Append-only record of organizer and staff actions (who did what, to which resource, with which
/// outcome). One log per service; resolve it with <c>[FromKeyedServices(AuditLogs.X)]</c>.
/// </summary>
public interface IAuditLog
{
    Task RecordAsync(AuditEntry entry, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditEntryResponse>> ForOrganizationAsync(Guid organizationId, int limit, CancellationToken cancellationToken = default);
}

public static class AuditLogs
{
    public const string Events = "events";

    public const string Organizations = "organizations";

    public const string Payments = "payments";

    public const string Ticketing = "ticketing";
}
