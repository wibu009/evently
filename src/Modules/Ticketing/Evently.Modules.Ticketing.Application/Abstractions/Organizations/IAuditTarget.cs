namespace Evently.Modules.Ticketing.Application.Abstractions.Organizations;

/// <summary>A request about one thing inside the organization: the audit log names that thing instead of the organization.</summary>
public interface IAuditTarget
{
    Guid AuditTargetId { get; }
}
