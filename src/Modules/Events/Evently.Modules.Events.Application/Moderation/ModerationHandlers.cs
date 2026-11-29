using System.Data.Common;
using Dapper;
using Evently.Common.Application.Auditing;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Moderation;
using Evently.Modules.Events.Domain.Organizations;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Events.Application.Moderation;

internal sealed class SubmitModerationReportCommandValidator : AbstractValidator<SubmitModerationReportCommand>
{
    public SubmitModerationReportCommandValidator()
    {
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.Details).NotEmpty().MinimumLength(10).MaximumLength(ModerationReport.MaxDetailsLength);
    }
}

internal sealed class TakedownEventCommandValidator : AbstractValidator<TakedownEventCommand>
{
    public TakedownEventCommandValidator()
    {
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.ReasonCode).NotEmpty().MaximumLength(60);
        RuleFor(x => x.PublicNotice).NotEmpty().MaximumLength(500);
    }
}

internal sealed class AddBlockedIdentityCommandValidator : AbstractValidator<AddBlockedIdentityCommand>
{
    public AddBlockedIdentityCommandValidator()
    {
        RuleFor(x => x.RawValue).NotEmpty().MaximumLength(254);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
    }
}

internal sealed class SubmitModerationReportCommandHandler(
    IEventRepository eventRepository,
    IModerationReportRepository reportRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<SubmitModerationReportCommand, SubmitModerationReportResponse>
{
    public async Task<Result<SubmitModerationReportResponse>> Handle(
        SubmitModerationReportCommand request,
        CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null || @event.Status == EventStatus.Draft)
        {
            return Result.Failure<SubmitModerationReportResponse>(EventErrors.NotFound(request.EventId));
        }

        Result<ModerationReport> report = ModerationReport.Create(
            @event.Id,
            @event.OrganizationId,
            request.ReporterUserId,
            request.ReporterEmail,
            request.Category,
            request.Details,
            request.EvidenceUrl,
            dateTimeProvider.UtcNow);

        if (report.IsFailure)
        {
            return Result.Failure<SubmitModerationReportResponse>(report.Error);
        }

        reportRepository.Insert(report.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new SubmitModerationReportResponse(report.Value.Id, report.Value.ReferenceNumber);
    }
}

internal sealed class GetModerationQueueQueryHandler(
    IDbConnectionFactory dbConnectionFactory,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetModerationQueueQuery, ModerationQueueResponse>
{
    public async Task<Result<ModerationQueueResponse>> Handle(
        GetModerationQueueQuery request,
        CancellationToken cancellationToken)
    {
        int? statusFilter = Enum.TryParse<ModerationReportStatus>(request.Status, ignoreCase: true, out ModerationReportStatus s)
            ? (int)s
            : null;
        int? categoryFilter = Enum.TryParse<ModerationReportCategory>(request.Category, ignoreCase: true, out ModerationReportCategory c)
            ? (int)c
            : null;

        const string reportsSql =
            """
            SELECT r.id AS Id, r.event_id AS EventId, e.title AS EventTitle,
                   CASE e.status WHEN 0 THEN 'Draft' WHEN 1 THEN 'Published' WHEN 2 THEN 'Completed' WHEN 3 THEN 'Canceled' ELSE 'TakenDown' END AS EventStatus,
                   r.organization_id AS OrganizationId, o.name AS OrganizationName,
                   r.reference_number AS ReferenceNumber,
                   CASE r.category WHEN 0 THEN 'Fraud' WHEN 1 THEN 'IllegalContent' WHEN 2 THEN 'Copyright' WHEN 3 THEN 'NoPermit' WHEN 4 THEN 'RegulatoryOrder' ELSE 'Other' END AS Category,
                   CASE r.status WHEN 0 THEN 'Open' WHEN 1 THEN 'Reviewing' WHEN 2 THEN 'ResolvedTakedown' ELSE 'Dismissed' END AS Status,
                   r.details AS Details, r.evidence_url AS EvidenceUrl, r.reporter_email AS ReporterEmail,
                   r.reported_at_utc AS ReportedAtUtc, r.reviewed_at_utc AS ReviewedAtUtc, r.resolution_note AS ResolutionNote
            FROM events.moderation_reports r
            JOIN events.events e ON e.id = r.event_id
            JOIN events.organizations o ON o.id = r.organization_id
            WHERE (@Status::int IS NULL OR r.status = @Status)
              AND (@Category::int IS NULL OR r.category = @Category)
            ORDER BY r.status ASC, r.reported_at_utc ASC
            LIMIT 200
            """;

        const string flaggedSql =
            """
            SELECT e.id AS EventId, e.title AS Title, e.organization_id AS OrganizationId, o.name AS OrganizationName,
                   CASE e.status WHEN 0 THEN 'Draft' WHEN 1 THEN 'Published' WHEN 2 THEN 'Completed' WHEN 3 THEN 'Canceled' ELSE 'TakenDown' END AS Status,
                   e.flag_reason AS FlagReason, e.start_at_utc AS StartAtUtc
            FROM events.events e
            JOIN events.organizations o ON o.id = e.organization_id
            WHERE e.flagged_for_review = TRUE AND e.status <> 4
            ORDER BY e.start_at_utc ASC
            LIMIT 100
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<ReportRow> reportRows = (await connection.QueryAsync<ReportRow>(
            new CommandDefinition(reportsSql, new { Status = statusFilter, Category = categoryFilter }, cancellationToken: cancellationToken))).AsList();

        List<FlaggedEventSummary> flagged = (await connection.QueryAsync<FlaggedEventSummary>(
            new CommandDefinition(flaggedSql, cancellationToken: cancellationToken))).AsList();

        DateTime utcNow = dateTimeProvider.UtcNow;
        var reports = reportRows
            .Select(r =>
            {
                DateTime end = r.ReviewedAtUtc ?? utcNow;
                double slaMinutes = Math.Max(0, (end - r.ReportedAtUtc).TotalMinutes);
                return new ModerationReportSummary(
                    r.Id,
                    r.EventId,
                    r.EventTitle,
                    r.EventStatus,
                    r.OrganizationId,
                    r.OrganizationName,
                    r.ReferenceNumber,
                    r.Category,
                    r.Status,
                    r.Details,
                    r.EvidenceUrl,
                    r.ReporterEmail,
                    r.ReportedAtUtc,
                    Math.Round(slaMinutes, 1),
                    r.ReviewedAtUtc,
                    r.ResolutionNote);
            })
            .ToList();

        return new ModerationQueueResponse(reports, flagged);
    }

    private sealed record ReportRow(
        Guid Id,
        Guid EventId,
        string EventTitle,
        string EventStatus,
        Guid OrganizationId,
        string OrganizationName,
        string ReferenceNumber,
        string Category,
        string Status,
        string Details,
        string? EvidenceUrl,
        string? ReporterEmail,
        DateTime ReportedAtUtc,
        DateTime? ReviewedAtUtc,
        string? ResolutionNote);
}

internal sealed class DismissModerationReportCommandHandler(
    IModerationReportRepository reportRepository,
    IDateTimeProvider dateTimeProvider,
    [FromKeyedServices(AuditLogs.Events)] IAuditLog auditLog,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DismissModerationReportCommand>
{
    public async Task<Result> Handle(DismissModerationReportCommand request, CancellationToken cancellationToken)
    {
        ModerationReport? report = await reportRepository.GetAsync(request.ReportId, cancellationToken);
        if (report is null)
        {
            return Result.Failure(ModerationErrors.ReportNotFound(request.ReportId));
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        Result dismissed = report.Dismiss(request.ModeratorId, request.Note, utcNow);
        if (dismissed.IsFailure)
        {
            return dismissed;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditLog.RecordAsync(
            new AuditEntry(
                report.OrganizationId,
                request.ModeratorId,
                "Console.DismissReport",
                report.Id,
                AuditOutcome.Succeeded,
                request.Note,
                utcNow),
            cancellationToken);

        return Result.Success();
    }
}

internal sealed class TakedownEventCommandHandler(
    IEventRepository eventRepository,
    IOrganizationRepository organizationRepository,
    IModerationReportRepository reportRepository,
    IBlockedIdentityRepository blockedIdentityRepository,
    IEventRevisionRecorder revisionRecorder,
    IDateTimeProvider dateTimeProvider,
    [FromKeyedServices(AuditLogs.Events)] IAuditLog auditLog,
    IUnitOfWork unitOfWork)
    : ICommandHandler<TakedownEventCommand>
{
    public async Task<Result> Handle(TakedownEventCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetWithImagesAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        Result takenDown = @event.Takedown(
            request.ModeratorId,
            request.ReasonCode,
            request.PublicNotice,
            request.LegalBasisRef,
            utcNow);

        if (takenDown.IsFailure)
        {
            return takenDown;
        }

        IReadOnlyList<ModerationReport> openReports = await reportRepository.GetOpenForEventAsync(@event.Id, cancellationToken);
        foreach (ModerationReport report in openReports)
        {
            report.ResolveByTakedown(request.ModeratorId, $"Takedown ({request.ReasonCode})", utcNow);
        }

        if (request.ReportId is { } specificId)
        {
            ModerationReport? specific = await reportRepository.GetAsync(specificId, cancellationToken);
            specific?.ResolveByTakedown(request.ModeratorId, $"Takedown ({request.ReasonCode})", utcNow);
        }

        if (request.SuspendOrganization || request.BlacklistIdentities)
        {
            Organization? organization = await organizationRepository.GetAsync(@event.OrganizationId, cancellationToken);
            if (organization is not null)
            {
                if (request.SuspendOrganization && organization.Status != Common.Domain.Organizations.OrganizationStatus.Suspended)
                {
                    _ = organization.Suspend($"Policy takedown on event {@event.Id}: {request.ReasonCode}", utcNow);
                }

                if (request.BlacklistIdentities)
                {
                    string reason = $"Takedown ({request.ReasonCode}) on event {@event.Id}";
                    await BlockIfNewAsync(BlockedIdentityKind.BillingEmail, organization.Seller?.BillingEmail, organization.Id, reason, request.ModeratorId, utcNow, cancellationToken);
                    await BlockIfNewAsync(BlockedIdentityKind.TaxId, organization.Seller?.TaxId, organization.Id, reason, request.ModeratorId, utcNow, cancellationToken);

                    foreach (OrganizationMember owner in organization.Members.Where(m => m.Role == Common.Domain.Organizations.OrganizationRole.Owner && m.UserId is not null))
                    {
                        await BlockIfNewAsync(BlockedIdentityKind.OwnerUserId, owner.UserId!.Value.ToString(), organization.Id, reason, request.ModeratorId, utcNow, cancellationToken);
                    }
                }
            }
        }

        await revisionRecorder.RecordAsync(@event, "TakenDown", request.ModeratorId, request.ClientIp, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditLog.RecordAsync(
            new AuditEntry(
                @event.OrganizationId,
                request.ModeratorId,
                "Console.TakedownEvent",
                @event.Id,
                AuditOutcome.Succeeded,
                $"{request.ReasonCode} | ref:{request.LegalBasisRef ?? "none"}",
                utcNow),
            cancellationToken);

        return Result.Success();
    }

    private async Task BlockIfNewAsync(
        BlockedIdentityKind kind,
        string? rawValue,
        Guid organizationId,
        string reason,
        Guid moderatorId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return;
        }

        if (!await blockedIdentityRepository.IsBlockedAsync(kind, rawValue, cancellationToken))
        {
            blockedIdentityRepository.Insert(BlockedIdentity.Create(kind, rawValue, organizationId, reason, moderatorId, utcNow));
        }
    }
}

internal sealed class ClearEventFlagCommandHandler(
    IEventRepository eventRepository,
    IDateTimeProvider dateTimeProvider,
    [FromKeyedServices(AuditLogs.Events)] IAuditLog auditLog,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ClearEventFlagCommand>
{
    public async Task<Result> Handle(ClearEventFlagCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        @event.ClearFlag();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditLog.RecordAsync(
            new AuditEntry(@event.OrganizationId, request.ModeratorId, "Console.ClearEventFlag", @event.Id, AuditOutcome.Succeeded, null, dateTimeProvider.UtcNow),
            cancellationToken);

        return Result.Success();
    }
}

internal sealed class GetBlockedIdentitiesQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetBlockedIdentitiesQuery, IReadOnlyList<BlockedIdentityResponse>>
{
    public async Task<Result<IReadOnlyList<BlockedIdentityResponse>>> Handle(
        GetBlockedIdentitiesQuery request,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT id AS Id,
                   CASE kind WHEN 0 THEN 'TaxId' WHEN 1 THEN 'BillingEmail' WHEN 2 THEN 'OwnerUserId' ELSE 'MerchantFingerprint' END AS Kind,
                   masked_hint AS MaskedHint, source_organization_id AS SourceOrganizationId,
                   reason AS Reason, blocked_at_utc AS BlockedAtUtc, is_active AS IsActive
            FROM events.blocked_identities
            WHERE (@ActiveOnly = FALSE OR is_active = TRUE)
            ORDER BY blocked_at_utc DESC
            LIMIT 200
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<BlockedIdentityResponse> rows = (await connection.QueryAsync<BlockedIdentityResponse>(
            new CommandDefinition(sql, new { request.ActiveOnly }, cancellationToken: cancellationToken))).AsList();

        return rows;
    }
}

internal sealed class AddBlockedIdentityCommandHandler(
    IBlockedIdentityRepository repository,
    IDateTimeProvider dateTimeProvider,
    [FromKeyedServices(AuditLogs.Events)] IAuditLog auditLog,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AddBlockedIdentityCommand, BlockedIdentityResponse>
{
    public async Task<Result<BlockedIdentityResponse>> Handle(
        AddBlockedIdentityCommand request,
        CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;
        var blocked = BlockedIdentity.Create(
            request.Kind,
            request.RawValue,
            request.SourceOrganizationId,
            request.Reason,
            request.ModeratorId,
            utcNow);

        repository.Insert(blocked);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditLog.RecordAsync(
            new AuditEntry(
                request.SourceOrganizationId,
                request.ModeratorId,
                "Console.BlockIdentity",
                blocked.Id,
                AuditOutcome.Succeeded,
                $"{request.Kind}:{blocked.MaskedHint}",
                utcNow),
            cancellationToken);

        return new BlockedIdentityResponse(
            blocked.Id,
            blocked.Kind.ToString(),
            blocked.MaskedHint,
            blocked.SourceOrganizationId,
            blocked.Reason,
            blocked.BlockedAtUtc,
            blocked.IsActive);
    }
}

internal sealed class RemoveBlockedIdentityCommandHandler(
    IBlockedIdentityRepository repository,
    IDateTimeProvider dateTimeProvider,
    [FromKeyedServices(AuditLogs.Events)] IAuditLog auditLog,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RemoveBlockedIdentityCommand>
{
    public async Task<Result> Handle(RemoveBlockedIdentityCommand request, CancellationToken cancellationToken)
    {
        BlockedIdentity? blocked = await repository.GetAsync(request.Id, cancellationToken);
        if (blocked is null)
        {
            return Result.Failure(ModerationErrors.BlockedIdentityNotFound(request.Id));
        }

        blocked.Deactivate();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditLog.RecordAsync(
            new AuditEntry(
                blocked.SourceOrganizationId,
                request.ModeratorId,
                "Console.UnblockIdentity",
                blocked.Id,
                AuditOutcome.Succeeded,
                blocked.MaskedHint,
                dateTimeProvider.UtcNow),
            cancellationToken);

        return Result.Success();
    }
}

internal sealed class GetEventEvidenceBundleQueryHandler(
    IDbConnectionFactory dbConnectionFactory,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetEventEvidenceBundleQuery, EvidenceBundleResponse>
{
    public async Task<Result<EvidenceBundleResponse>> Handle(
        GetEventEvidenceBundleQuery request,
        CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        const string eventSql =
            """
            SELECT e.id AS Id, e.organization_id AS OrganizationId, e.title AS Title,
                   CASE e.status WHEN 0 THEN 'Draft' WHEN 1 THEN 'Published' WHEN 2 THEN 'Completed' WHEN 3 THEN 'Canceled' ELSE 'TakenDown' END AS Status,
                   e.legal_hold AS LegalHold, e.published_at_utc AS PublishedAtUtc, e.taken_down_at_utc AS TakenDownAtUtc,
                   e.taken_down_by AS TakenDownBy, e.takedown_reason_code AS TakedownReasonCode,
                   e.takedown_public_notice AS TakedownPublicNotice, e.takedown_legal_basis_ref AS TakedownLegalBasisRef,
                   o.name AS OrgName, o.slug AS OrgSlug,
                   CASE o.status WHEN 1 THEN 'Verified' WHEN 2 THEN 'Suspended' ELSE 'Unverified' END AS OrgStatus,
                   CASE o.seller_entity_type WHEN 1 THEN 'Business' WHEN 0 THEN 'Individual' ELSE NULL END AS SellerEntityType,
                   o.seller_legal_name AS SellerLegalName, o.seller_country_code AS SellerCountryCode,
                   o.seller_tax_id AS SellerTaxId, o.seller_address AS SellerAddress,
                   o.seller_billing_email AS SellerBillingEmail, COALESCE(o.seller_vat_registered, FALSE) AS SellerVatRegistered,
                   o.seller_agreement_version AS SellerAgreementVersion
            FROM events.events e
            JOIN events.organizations o ON o.id = e.organization_id
            WHERE e.id = @EventId
            """;

        EventOrgRow? row = await connection.QuerySingleOrDefaultAsync<EventOrgRow>(
            new CommandDefinition(eventSql, new { request.EventId }, cancellationToken: cancellationToken));

        if (row is null)
        {
            return Result.Failure<EvidenceBundleResponse>(EventErrors.NotFound(request.EventId));
        }

        const string agreementsSql =
            """
            SELECT id AS Id, version AS Version, agreement_text_sha256 AS AgreementTextSha256,
                   accepted_by AS AcceptedBy, accepted_at_utc AS AcceptedAtUtc, client_ip AS ClientIp,
                   user_agent AS UserAgent, seller_snapshot::text AS SellerSnapshot
            FROM events.organization_seller_agreements
            WHERE organization_id = @OrganizationId
            ORDER BY accepted_at_utc ASC
            """;

        const string attestationsSql =
            """
            SELECT id AS Id, actor_id AS ActorId, attestation_version AS AttestationVersion,
                   attestation_text_sha256 AS AttestationTextSha256, permit_reference AS PermitReference,
                   client_ip AS ClientIp, user_agent AS UserAgent, attested_at_utc AS AttestedAtUtc
            FROM events.event_publish_attestations
            WHERE event_id = @EventId
            ORDER BY attested_at_utc ASC
            """;

        const string revisionsSql =
            """
            SELECT id AS Id, revision_number AS RevisionNumber, action AS Action, actor_id AS ActorId,
                   client_ip AS ClientIp, occurred_at_utc AS OccurredAtUtc, snapshot_json::text AS SnapshotJson
            FROM events.event_revisions
            WHERE event_id = @EventId
            ORDER BY revision_number ASC
            """;

        const string reportsSql =
            """
            SELECT r.id AS Id, r.event_id AS EventId, @Title AS EventTitle, @Status AS EventStatus,
                   r.organization_id AS OrganizationId, @OrgName AS OrganizationName, r.reference_number AS ReferenceNumber,
                   CASE r.category WHEN 0 THEN 'Fraud' WHEN 1 THEN 'IllegalContent' WHEN 2 THEN 'Copyright' WHEN 3 THEN 'NoPermit' WHEN 4 THEN 'RegulatoryOrder' ELSE 'Other' END AS Category,
                   CASE r.status WHEN 0 THEN 'Open' WHEN 1 THEN 'Reviewing' WHEN 2 THEN 'ResolvedTakedown' ELSE 'Dismissed' END AS Status,
                   r.details AS Details, r.evidence_url AS EvidenceUrl, r.reporter_email AS ReporterEmail,
                   r.reported_at_utc AS ReportedAtUtc, r.reviewed_at_utc AS ReviewedAtUtc, r.resolution_note AS ResolutionNote
            FROM events.moderation_reports r
            WHERE r.event_id = @EventId
            ORDER BY r.reported_at_utc ASC
            """;

        const string auditSql =
            """
            SELECT id AS Id, actor_id AS ActorId, action AS Action, target_id AS TargetId,
                   CASE outcome WHEN 0 THEN 'Succeeded' WHEN 1 THEN 'Failed' ELSE 'Denied' END AS Outcome,
                   detail AS Detail, occurred_at_utc AS OccurredAtUtc
            FROM events.audit_log
            WHERE target_id = @EventId OR organization_id = @OrganizationId
            ORDER BY occurred_at_utc ASC
            LIMIT 500
            """;

        DateTime utcNow = dateTimeProvider.UtcNow;

        List<EvidenceAgreementRow> agreements = (await connection.QueryAsync<EvidenceAgreementRow>(
            new CommandDefinition(agreementsSql, new { row.OrganizationId }, cancellationToken: cancellationToken))).AsList();

        List<EvidenceAttestationRow> attestations = (await connection.QueryAsync<EvidenceAttestationRow>(
            new CommandDefinition(attestationsSql, new { request.EventId }, cancellationToken: cancellationToken))).AsList();

        List<EvidenceRevisionRow> revisions = (await connection.QueryAsync<EvidenceRevisionRow>(
            new CommandDefinition(revisionsSql, new { request.EventId }, cancellationToken: cancellationToken))).AsList();

        List<ReportRow> reportRows = (await connection.QueryAsync<ReportRow>(
            new CommandDefinition(reportsSql, new { request.EventId, row.Title, row.Status, row.OrgName }, cancellationToken: cancellationToken))).AsList();

        List<EvidenceAuditRow> audit = (await connection.QueryAsync<EvidenceAuditRow>(
            new CommandDefinition(auditSql, new { request.EventId, row.OrganizationId }, cancellationToken: cancellationToken))).AsList();

        var reports = reportRows
            .Select(r => new ModerationReportSummary(
                r.Id, r.EventId, r.EventTitle, r.EventStatus, r.OrganizationId, r.OrganizationName,
                r.ReferenceNumber, r.Category, r.Status, r.Details, r.EvidenceUrl, r.ReporterEmail,
                r.ReportedAtUtc,
                Math.Round(Math.Max(0, ((r.ReviewedAtUtc ?? utcNow) - r.ReportedAtUtc).TotalMinutes), 1),
                r.ReviewedAtUtc,
                r.ResolutionNote))
            .ToList();

        return new EvidenceBundleResponse(
            utcNow,
            new EvidenceEventSummary(
                row.Id, row.Title, row.Status, row.LegalHold, row.PublishedAtUtc, row.TakenDownAtUtc,
                row.TakenDownBy, row.TakedownReasonCode, row.TakedownPublicNotice, row.TakedownLegalBasisRef),
            new EvidenceOrganizationSummary(
                row.OrganizationId, row.OrgName, row.OrgSlug, row.OrgStatus, row.SellerEntityType,
                row.SellerLegalName, row.SellerCountryCode, row.SellerTaxId, row.SellerAddress,
                row.SellerBillingEmail, row.SellerVatRegistered, row.SellerAgreementVersion),
            agreements,
            attestations,
            revisions,
            reports,
            audit);
    }

    private sealed record EventOrgRow(
        Guid Id,
        Guid OrganizationId,
        string Title,
        string Status,
        bool LegalHold,
        DateTime? PublishedAtUtc,
        DateTime? TakenDownAtUtc,
        Guid? TakenDownBy,
        string? TakedownReasonCode,
        string? TakedownPublicNotice,
        string? TakedownLegalBasisRef,
        string OrgName,
        string OrgSlug,
        string OrgStatus,
        string? SellerEntityType,
        string? SellerLegalName,
        string? SellerCountryCode,
        string? SellerTaxId,
        string? SellerAddress,
        string? SellerBillingEmail,
        bool SellerVatRegistered,
        string? SellerAgreementVersion);

    private sealed record ReportRow(
        Guid Id,
        Guid EventId,
        string EventTitle,
        string EventStatus,
        Guid OrganizationId,
        string OrganizationName,
        string ReferenceNumber,
        string Category,
        string Status,
        string Details,
        string? EvidenceUrl,
        string? ReporterEmail,
        DateTime ReportedAtUtc,
        DateTime? ReviewedAtUtc,
        string? ResolutionNote);
}
