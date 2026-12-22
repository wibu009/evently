using System.Data.Common;
using System.Globalization;
using Dapper;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Console.Api.Data;
using Microsoft.Extensions.Options;

namespace Evently.Console.Api.Security;

internal sealed record StaffResponse(
    Guid Id,
    string? Email,
    string? DisplayName,
    DateTime LastSeenAtUtc,
    DateTime? LockedAtUtc,
    Guid? LockedBy,
    string? LockReason);

internal sealed record ApprovalResponse(
    Guid Id,
    Guid RequesterId,
    string? RequesterName,
    string Scope,
    string Resource,
    string Reason,
    string Status,
    DateTime RequestedAtUtc,
    DateTime ExpiresAtUtc);

internal sealed record SecurityLogResponse(
    Guid Id,
    Guid StaffId,
    string? StaffName,
    string Action,
    string Outcome,
    string? Scope,
    string? Resource,
    string? Reason,
    DateTime OccurredAtUtc);

internal sealed record AccessUsage(int Reveals, int Exports);

internal enum AccessDecision
{
    Granted,
    ApprovalMissing,
    OverQuota,
    OverQuotaAndLocked
}

/// <summary>A request for personal data in full, as the middleware understood it.</summary>
internal sealed record AccessAttempt(
    Guid StaffId,
    PersonalDataAccessKind Kind,
    string Scope,
    string Resource,
    string Reason,
    string? ClientAddress);

/// <summary>
/// The state behind the staff protections. Every decision is taken in the database under a per-account lock, so parallel
/// requests cannot slip past a quota or use one approval twice.
/// </summary>
internal sealed class StaffSecurityStore(
    IDbConnectionFactory dbConnectionFactory,
    IDateTimeProvider clock,
    IOptions<ConsoleOptions> options)
{
    private const string Granted = "Granted";
    private const string Denied = "Denied";
    private static readonly TimeSpan SeenInterval = TimeSpan.FromMinutes(5);

    private readonly DataProtectionOptions _limits = options.Value.DataProtection;

    /// <summary>Notes the account as active and says whether it is locked.</summary>
    public async Task<bool> TouchAsync(Guid staffId, string? email, string? displayName, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        SeenRow? seen = await connection.QuerySingleOrDefaultAsync<SeenRow>(new CommandDefinition(
            "SELECT last_seen_at_utc AS LastSeenAtUtc, locked_at_utc AS LockedAtUtc FROM console.staff_accounts WHERE id = @StaffId",
            new { StaffId = staffId },
            cancellationToken: cancellationToken));

        if (seen is null || now - seen.LastSeenAtUtc > SeenInterval)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO console.staff_accounts (id, email, display_name, first_seen_at_utc, last_seen_at_utc)
                VALUES (@StaffId, @Email, @DisplayName, @Now, @Now)
                ON CONFLICT (id) DO UPDATE SET email = @Email, display_name = @DisplayName, last_seen_at_utc = @Now
                """,
                new { StaffId = staffId, Email = Cut(email, 320), DisplayName = Cut(displayName, 200), Now = now },
                cancellationToken: cancellationToken));
        }

        return seen?.LockedAtUtc is not null;
    }

    /// <summary>Checks the quota and the approval and writes the log entry, all or nothing, before any data is read.</summary>
    public async Task<AccessDecision> AuthorizeAccessAsync(AccessAttempt attempt, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        string action = attempt.Kind == PersonalDataAccessKind.Export ? "Export" : "Reveal";
        int quota = attempt.Kind == PersonalDataAccessKind.Export ? _limits.DailyExports : _limits.DailyReveals;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
        await SerializeAsync(connection, transaction, attempt.StaffId, cancellationToken);

        // Re-read under the lock: an account locked a moment ago must not get one more file.
        bool locked = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM console.staff_accounts WHERE id = @StaffId AND locked_at_utc IS NOT NULL)",
            new { attempt.StaffId }, transaction, cancellationToken: cancellationToken));

        CountRow used = await connection.QuerySingleAsync<CountRow>(new CommandDefinition(
            """
            SELECT COUNT(*) FILTER (WHERE outcome = 'Granted' AND action = @Action)::int AS GrantedCount,
                   COUNT(*) FILTER (WHERE outcome = 'OverQuota')::int AS OverQuotaCount
            FROM console.security_log
            WHERE staff_id = @StaffId AND occurred_at_utc > @Since
              AND occurred_at_utc > COALESCE((SELECT MAX(u.occurred_at_utc) FROM console.security_log u
                                              WHERE u.action = 'UnlockStaff' AND u.reference_id = @StaffId), '-infinity')
            """,
            new { attempt.StaffId, Action = action, Since = now.AddDays(-1) },
            transaction,
            cancellationToken: cancellationToken));

        if (locked || used.GrantedCount >= quota)
        {
            bool lockNow = !locked && used.OverQuotaCount + 1 >= _limits.DeniedAttemptsBeforeLock;
            await LogAsync(connection, transaction, Entry(attempt, action, "OverQuota", null, now), cancellationToken);
            if (lockNow)
            {
                await LockAsync(connection, transaction, attempt.StaffId, lockedBy: null, "Daily limit for personal data exceeded", now, cancellationToken);
                await LogAsync(connection, transaction, Entry(attempt, "AutoLock", Granted, attempt.StaffId, now), cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return locked || lockNow ? AccessDecision.OverQuotaAndLocked : AccessDecision.OverQuota;
        }

        Guid? approvalId = null;
        if (attempt.Kind == PersonalDataAccessKind.Export && _limits.ExportApprovalRequired)
        {
            approvalId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                """
                UPDATE console.export_approvals SET status = @Used, used_at_utc = @Now
                WHERE id = (SELECT id FROM console.export_approvals
                            WHERE requester_id = @StaffId AND scope = @Scope AND resource = @Resource
                              AND status = @Approved AND expires_at_utc > @Now
                            ORDER BY expires_at_utc LIMIT 1 FOR UPDATE)
                RETURNING id
                """,
                new
                {
                    attempt.StaffId, attempt.Scope, attempt.Resource, Now = now,
                    Used = (int)ExportApprovalStatus.Used, Approved = (int)ExportApprovalStatus.Approved
                },
                transaction,
                cancellationToken: cancellationToken));

            if (approvalId is null)
            {
                await LogAsync(connection, transaction, Entry(attempt, action, "ApprovalMissing", null, now), cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return AccessDecision.ApprovalMissing;
            }
        }

        await LogAsync(connection, transaction, Entry(attempt, action, Granted, approvalId, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return AccessDecision.Granted;
    }

    public async Task<AccessUsage> GetUsageAsync(Guid staffId, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleAsync<AccessUsage>(new CommandDefinition(
            """
            SELECT COUNT(*) FILTER (WHERE action = 'Reveal')::int AS Reveals, COUNT(*) FILTER (WHERE action = 'Export')::int AS Exports
            FROM console.security_log
            WHERE staff_id = @StaffId AND outcome = 'Granted' AND occurred_at_utc > @Since
              AND occurred_at_utc > COALESCE((SELECT MAX(u.occurred_at_utc) FROM console.security_log u
                                              WHERE u.action = 'UnlockStaff' AND u.reference_id = @StaffId), '-infinity')
            """,
            new { StaffId = staffId, Since = clock.UtcNow.AddDays(-1) },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<StaffResponse>> GetStaffAsync(CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return (await connection.QueryAsync<StaffResponse>(new CommandDefinition(
            """
            SELECT id AS Id, email AS Email, display_name AS DisplayName, last_seen_at_utc AS LastSeenAtUtc,
                   locked_at_utc AS LockedAtUtc, locked_by AS LockedBy, lock_reason AS LockReason
            FROM console.staff_accounts
            ORDER BY locked_at_utc IS NULL, last_seen_at_utc DESC
            LIMIT 200
            """,
            cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<SecurityLogResponse>> GetLogAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return (await connection.QueryAsync<SecurityLogResponse>(new CommandDefinition(
            """
            SELECT l.id AS Id, l.staff_id AS StaffId, COALESCE(s.display_name, s.email) AS StaffName, l.action AS Action,
                   l.outcome AS Outcome, l.scope AS Scope, l.resource AS Resource, l.reason AS Reason, l.occurred_at_utc AS OccurredAtUtc
            FROM console.security_log l
            LEFT JOIN console.staff_accounts s ON s.id = l.staff_id
            ORDER BY l.occurred_at_utc DESC, l.id DESC
            LIMIT @Limit OFFSET @Offset
            """,
            new { Limit = pageSize, Offset = (page - 1) * pageSize },
            cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<ApprovalResponse>> GetApprovalsAsync(CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return (await connection.QueryAsync<ApprovalResponse>(new CommandDefinition(
            """
            SELECT a.id AS Id, a.requester_id AS RequesterId, COALESCE(s.display_name, s.email) AS RequesterName, a.scope AS Scope,
                   a.resource AS Resource, a.reason AS Reason,
                   CASE a.status WHEN 1 THEN 'Approved' ELSE 'Pending' END AS Status,
                   a.requested_at_utc AS RequestedAtUtc, a.expires_at_utc AS ExpiresAtUtc
            FROM console.export_approvals a
            LEFT JOIN console.staff_accounts s ON s.id = a.requester_id
            WHERE a.status IN (0, 1) AND a.expires_at_utc > @Now
            ORDER BY a.requested_at_utc DESC
            LIMIT 100
            """,
            new { Now = clock.UtcNow },
            cancellationToken: cancellationToken))).AsList();
    }

    public async Task<Guid> RequestApprovalAsync(AccessAttempt attempt, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
        await SerializeAsync(connection, transaction, attempt.StaffId, cancellationToken);

        // Asking twice for the same file keeps one request, so the queue cannot be flooded with copies.
        Guid? open = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
            """
            SELECT id FROM console.export_approvals
            WHERE requester_id = @StaffId AND scope = @Scope AND resource = @Resource AND status IN (0, 1) AND expires_at_utc > @Now
            LIMIT 1
            """,
            new { attempt.StaffId, attempt.Scope, attempt.Resource, Now = now },
            transaction,
            cancellationToken: cancellationToken));
        if (open is { } existing)
        {
            return existing;
        }

        var id = Guid.CreateVersion7();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO console.export_approvals (id, requester_id, scope, resource, reason, status, requested_at_utc, expires_at_utc)
            VALUES (@Id, @StaffId, @Scope, @Resource, @Reason, 0, @Now, @ExpiresAt)
            """,
            new
            {
                Id = id, attempt.StaffId, attempt.Scope, attempt.Resource, attempt.Reason, Now = now,
                ExpiresAt = now.AddMinutes(_limits.ApprovalLifetimeMinutes)
            },
            transaction,
            cancellationToken: cancellationToken));
        await LogAsync(connection, transaction, Entry(attempt, "RequestApproval", Granted, id, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return id;
    }

    public async Task<Result> DecideApprovalAsync(Guid staffId, Guid approvalId, bool approve, string? clientAddress, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
        await SerializeAsync(connection, transaction, staffId, cancellationToken);

        ApprovalRow? approval = await connection.QuerySingleOrDefaultAsync<ApprovalRow>(new CommandDefinition(
            """
            SELECT requester_id AS RequesterId, scope AS Scope, resource AS Resource, reason AS Reason
            FROM console.export_approvals
            WHERE id = @ApprovalId AND status = 0 AND expires_at_utc > @Now
            FOR UPDATE
            """,
            new { ApprovalId = approvalId, Now = now },
            transaction,
            cancellationToken: cancellationToken));
        if (approval is null)
        {
            return Result.Failure(StaffSecurityErrors.ApprovalNotFound);
        }

        var entry = new SecurityLogEntry
        {
            Id = Guid.CreateVersion7(),
            StaffId = staffId,
            Action = approve ? "ApproveExport" : "RejectExport",
            Outcome = approval.RequesterId == staffId ? Denied : Granted,
            Scope = approval.Scope,
            Resource = approval.Resource,
            Reason = approval.Reason,
            ReferenceId = approvalId,
            ClientAddress = clientAddress,
            OccurredAtUtc = now
        };

        if (approval.RequesterId == staffId)
        {
            await LogAsync(connection, transaction, entry, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result.Failure(StaffSecurityErrors.OwnApproval);
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE console.export_approvals
            SET status = @Status, decided_by = @StaffId, decided_at_utc = @Now, expires_at_utc = @ExpiresAt
            WHERE id = @ApprovalId
            """,
            new
            {
                ApprovalId = approvalId, StaffId = staffId, Now = now,
                Status = (int)(approve ? ExportApprovalStatus.Approved : ExportApprovalStatus.Rejected),
                ExpiresAt = now.AddMinutes(_limits.ApprovalLifetimeMinutes)
            },
            transaction,
            cancellationToken: cancellationToken));
        await LogAsync(connection, transaction, entry, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    /// <summary>Takes effect on the account's next request, whatever tokens it still holds.</summary>
    public Task<Result> LockStaffAsync(Guid actorId, Guid staffId, string reason, string? clientAddress, CancellationToken cancellationToken) =>
        ChangeLockAsync(actorId, staffId, reason, clientAddress, isLock: true, cancellationToken);

    public Task<Result> UnlockStaffAsync(Guid actorId, Guid staffId, string reason, string? clientAddress, CancellationToken cancellationToken) =>
        actorId == staffId
            ? Task.FromResult(Result.Failure(StaffSecurityErrors.OwnUnlock))
            : ChangeLockAsync(actorId, staffId, reason, clientAddress, isLock: false, cancellationToken);

    private async Task<Result> ChangeLockAsync(Guid actorId, Guid staffId, string reason, string? clientAddress, bool isLock, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
        await SerializeAsync(connection, transaction, staffId, cancellationToken);

        int changed = isLock
            ? await LockAsync(connection, transaction, staffId, actorId, reason, now, cancellationToken)
            : await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE console.staff_accounts SET locked_at_utc = NULL, locked_by = NULL, lock_reason = NULL WHERE id = @StaffId",
                new { StaffId = staffId }, transaction, cancellationToken: cancellationToken));
        if (changed == 0)
        {
            return Result.Failure(StaffSecurityErrors.StaffNotFound);
        }

        await LogAsync(connection, transaction, new SecurityLogEntry
        {
            Id = Guid.CreateVersion7(),
            StaffId = actorId,
            Action = isLock ? "LockStaff" : "UnlockStaff",
            Outcome = Granted,
            Reason = reason,
            ReferenceId = staffId,
            ClientAddress = clientAddress,
            OccurredAtUtc = now
        }, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    private static async Task<int> LockAsync(
        DbConnection connection, DbTransaction transaction, Guid staffId, Guid? lockedBy, string reason, DateTime now, CancellationToken cancellationToken)
    {
        // Whatever the account asked for or approved is void too: a second person's yes may have been the thief's.
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE console.export_approvals SET status = 2 WHERE status IN (0, 1) AND (requester_id = @StaffId OR decided_by = @StaffId)",
            new { StaffId = staffId }, transaction, cancellationToken: cancellationToken));

        return await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE console.staff_accounts
            SET locked_at_utc = COALESCE(locked_at_utc, @Now), locked_by = @LockedBy, lock_reason = @Reason
            WHERE id = @StaffId
            """,
            new { StaffId = staffId, LockedBy = lockedBy, Reason = reason, Now = now },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static Task<int> SerializeAsync(DbConnection connection, DbTransaction transaction, Guid staffId, CancellationToken cancellationToken) =>
        connection.ExecuteAsync(new CommandDefinition(
            "SELECT pg_advisory_xact_lock(hashtextextended(@Key, 0))",
            new { Key = string.Create(CultureInfo.InvariantCulture, $"console-staff:{staffId}") },
            transaction,
            cancellationToken: cancellationToken));

    private static SecurityLogEntry Entry(AccessAttempt attempt, string action, string outcome, Guid? referenceId, DateTime now) => new()
    {
        Id = Guid.CreateVersion7(),
        StaffId = attempt.StaffId,
        Action = action,
        Outcome = outcome,
        Scope = attempt.Scope,
        Resource = attempt.Resource,
        Reason = attempt.Reason,
        ReferenceId = referenceId,
        ClientAddress = attempt.ClientAddress,
        OccurredAtUtc = now
    };

    private static Task<int> LogAsync(DbConnection connection, DbTransaction transaction, SecurityLogEntry entry, CancellationToken cancellationToken) =>
        connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO console.security_log (id, staff_id, action, outcome, scope, resource, reason, reference_id, client_address, occurred_at_utc)
            VALUES (@Id, @StaffId, @Action, @Outcome, @Scope, @Resource, @Reason, @ReferenceId, @ClientAddress, @OccurredAtUtc)
            """,
            entry,
            transaction,
            cancellationToken: cancellationToken));

    private static string? Cut(string? value, int length) => value is { Length: > 0 } && value.Length > length ? value[..length] : value;

    private sealed record SeenRow(DateTime LastSeenAtUtc, DateTime? LockedAtUtc);

    private sealed record CountRow(int GrantedCount, int OverQuotaCount);

    private sealed record ApprovalRow(Guid RequesterId, string Scope, string Resource, string Reason);
}
