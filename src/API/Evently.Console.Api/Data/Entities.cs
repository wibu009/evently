namespace Evently.Console.Api.Data;

/// <summary>A member of staff who signed in to the Console at least once.</summary>
internal sealed class StaffAccount
{
    public Guid Id { get; init; }

    public string? Email { get; init; }

    public string? DisplayName { get; init; }

    public DateTime FirstSeenAtUtc { get; init; }

    public DateTime LastSeenAtUtc { get; init; }

    public DateTime? LockedAtUtc { get; init; }

    /// <summary>Null when the platform locked the account itself.</summary>
    public Guid? LockedBy { get; init; }

    public string? LockReason { get; init; }
}

/// <summary>Append-only: a database trigger refuses updates and deletes.</summary>
internal sealed class SecurityLogEntry
{
    public Guid Id { get; init; }

    public Guid StaffId { get; init; }

    public string Action { get; init; } = string.Empty;

    public string Outcome { get; init; } = string.Empty;

    public string? Scope { get; init; }

    public string? Resource { get; init; }

    public string? Reason { get; init; }

    /// <summary>The approval used, or the staff account acted on.</summary>
    public Guid? ReferenceId { get; init; }

    public string? ClientAddress { get; init; }

    public DateTime OccurredAtUtc { get; init; }
}

internal enum ExportApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Used = 3
}

/// <summary>One person asks, another decides, and the approval works once for exactly that file.</summary>
internal sealed class ExportApproval
{
    public Guid Id { get; init; }

    public Guid RequesterId { get; init; }

    public string Scope { get; init; } = string.Empty;

    public string Resource { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    public ExportApprovalStatus Status { get; init; }

    public DateTime RequestedAtUtc { get; init; }

    public DateTime ExpiresAtUtc { get; init; }

    public Guid? DecidedBy { get; init; }

    public DateTime? DecidedAtUtc { get; init; }

    public DateTime? UsedAtUtc { get; init; }
}
