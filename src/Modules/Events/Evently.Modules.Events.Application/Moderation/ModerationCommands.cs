#pragma warning disable CA1054, CA1056 // Evidence URLs are transported in JSON as validated strings by design.

using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.Moderation;

namespace Evently.Modules.Events.Application.Moderation;

public sealed record SubmitModerationReportResponse(Guid Id, string ReferenceNumber);

public sealed record SubmitModerationReportCommand(
    Guid EventId,
    Guid? ReporterUserId,
    string? ReporterEmail,
    ModerationReportCategory Category,
    string Details,
    string? EvidenceUrl) : ICommand<SubmitModerationReportResponse>;

public sealed record ModerationReportSummary(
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
    double SlaElapsedMinutes,
    DateTime? ReviewedAtUtc,
    string? ResolutionNote);

public sealed record FlaggedEventSummary(
    Guid EventId,
    string Title,
    Guid OrganizationId,
    string OrganizationName,
    string Status,
    string? FlagReason,
    DateTime StartAtUtc);

public sealed record ModerationQueueResponse(
    IReadOnlyList<ModerationReportSummary> Reports,
    IReadOnlyList<FlaggedEventSummary> FlaggedEvents);

public sealed record GetModerationQueueQuery(string? Status = null, string? Category = null)
    : IQuery<ModerationQueueResponse>;

public sealed record DismissModerationReportCommand(
    Guid ModeratorId,
    Guid ReportId,
    string Note) : ICommand;

public sealed record TakedownEventCommand(
    Guid ModeratorId,
    Guid EventId,
    string ReasonCode,
    string PublicNotice,
    string? LegalBasisRef,
    Guid? ReportId = null,
    bool SuspendOrganization = false,
    bool BlacklistIdentities = false,
    string? ClientIp = null) : ICommand;

public sealed record ClearEventFlagCommand(Guid ModeratorId, Guid EventId) : ICommand;

public sealed record BlockedIdentityResponse(
    Guid Id,
    string Kind,
    string MaskedHint,
    Guid? SourceOrganizationId,
    string Reason,
    DateTime BlockedAtUtc,
    bool IsActive);

public sealed record GetBlockedIdentitiesQuery(bool ActiveOnly = true)
    : IQuery<IReadOnlyList<BlockedIdentityResponse>>;

public sealed record AddBlockedIdentityCommand(
    Guid ModeratorId,
    BlockedIdentityKind Kind,
    string RawValue,
    string Reason,
    Guid? SourceOrganizationId = null) : ICommand<BlockedIdentityResponse>;

public sealed record RemoveBlockedIdentityCommand(Guid ModeratorId, Guid Id) : ICommand;

public sealed record EvidenceBundleResponse(
    DateTime GeneratedAtUtc,
    EvidenceEventSummary Event,
    EvidenceOrganizationSummary Organization,
    IReadOnlyList<EvidenceAgreementRow> SellerAgreements,
    IReadOnlyList<EvidenceAttestationRow> PublishAttestations,
    IReadOnlyList<EvidenceRevisionRow> Revisions,
    IReadOnlyList<ModerationReportSummary> Reports,
    IReadOnlyList<EvidenceAuditRow> AuditLog);

public sealed record EvidenceEventSummary(
    Guid Id,
    string Title,
    string Status,
    bool LegalHold,
    DateTime? PublishedAtUtc,
    DateTime? TakenDownAtUtc,
    Guid? TakenDownBy,
    string? TakedownReasonCode,
    string? TakedownPublicNotice,
    string? TakedownLegalBasisRef);

public sealed record EvidenceOrganizationSummary(
    Guid Id,
    string Name,
    string Slug,
    string Status,
    string? SellerEntityType,
    string? SellerLegalName,
    string? SellerCountryCode,
    string? SellerTaxId,
    string? SellerAddress,
    string? SellerBillingEmail,
    bool SellerVatRegistered,
    string? SellerAgreementVersion);

public sealed record EvidenceAgreementRow(
    Guid Id,
    string Version,
    string AgreementTextSha256,
    Guid AcceptedBy,
    DateTime AcceptedAtUtc,
    string? ClientIp,
    string? UserAgent,
    string SellerSnapshot);

public sealed record EvidenceAttestationRow(
    Guid Id,
    Guid ActorId,
    string AttestationVersion,
    string AttestationTextSha256,
    string? PermitReference,
    string? ClientIp,
    string? UserAgent,
    DateTime AttestedAtUtc);

public sealed record EvidenceRevisionRow(
    Guid Id,
    int RevisionNumber,
    string Action,
    Guid ActorId,
    string? ClientIp,
    DateTime OccurredAtUtc,
    string SnapshotJson);

public sealed record EvidenceAuditRow(
    Guid Id,
    Guid ActorId,
    string Action,
    Guid TargetId,
    string Outcome,
    string? Detail,
    DateTime OccurredAtUtc);

public sealed record GetEventEvidenceBundleQuery(Guid EventId) : IQuery<EvidenceBundleResponse>;
