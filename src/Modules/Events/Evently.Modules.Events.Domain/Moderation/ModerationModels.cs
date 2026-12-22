#pragma warning disable CA1054, CA1056 // Evidence URLs are EF-mapped strings validated as absolute http(s) at the boundary.

using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Moderation;

public enum ModerationReportCategory
{
    Fraud = 0,
    IllegalContent = 1,
    Copyright = 2,
    NoPermit = 3,
    RegulatoryOrder = 4,
    Other = 5
}

public enum ModerationReportStatus
{
    Open = 0,
    Reviewing = 1,
    ResolvedTakedown = 2,
    Dismissed = 3
}

public static class ModerationErrors
{
    public static Error ReportNotFound(Guid reportId) =>
        Error.NotFound("Moderation.ReportNotFound", $"Moderation report {reportId} was not found");

    public static readonly Error InvalidReport =
        Error.Problem("Moderation.InvalidReport", "Provide a valid report category and details");

    public static readonly Error ReportAlreadyClosed =
        Error.Conflict("Moderation.ReportAlreadyClosed", "This report has already been resolved");
}

public sealed class ModerationReport : Entity
{
    public const int MaxDetailsLength = 2000;
    public const int MaxEmailLength = 254;
    public const int MaxUrlLength = 500;

    private ModerationReport()
    {
    }

    public Guid Id { get; private init; }

    public Guid EventId { get; private init; }

    public Guid OrganizationId { get; private init; }

    public Guid? ReporterUserId { get; private init; }

    public string? ReporterEmail { get; private init; }

    public ModerationReportCategory Category { get; private init; }

    public string Details { get; private init; } = string.Empty;

    public string? EvidenceUrl { get; private init; }

    public string ReferenceNumber { get; private init; } = string.Empty;

    public ModerationReportStatus Status { get; private set; }

    public DateTime ReportedAtUtc { get; private init; }

    public DateTime? ReviewedAtUtc { get; private set; }

    public Guid? ReviewedBy { get; private set; }

    public string? ResolutionNote { get; private set; }

    public static Result<ModerationReport> Create(
        Guid eventId,
        Guid organizationId,
        Guid? reporterUserId,
        string? reporterEmail,
        ModerationReportCategory category,
        string details,
        string? evidenceUrl,
        DateTime utcNow)
    {
        if (!Enum.IsDefined(category))
        {
            return Result.Failure<ModerationReport>(ModerationErrors.InvalidReport);
        }

        string trimmedDetails = details?.Trim() ?? string.Empty;
        if (trimmedDetails.Length is < 10 or > MaxDetailsLength)
        {
            return Result.Failure<ModerationReport>(ModerationErrors.InvalidReport);
        }

        string? cleanUrl = null;
        if (!string.IsNullOrWhiteSpace(evidenceUrl))
        {
            if (!Uri.TryCreate(evidenceUrl.Trim(), UriKind.Absolute, out Uri? uri) ||
                uri.Scheme is not ("http" or "https") ||
                evidenceUrl.Trim().Length > MaxUrlLength)
            {
                return Result.Failure<ModerationReport>(ModerationErrors.InvalidReport);
            }

            cleanUrl = uri.AbsoluteUri;
        }

        var id = Guid.CreateVersion7();
        string reference = $"RPT-{utcNow:yyyy}-{id.ToString("N")[^8..].ToUpperInvariant()}";

        return new ModerationReport
        {
            Id = id,
            EventId = eventId,
            OrganizationId = organizationId,
            ReporterUserId = reporterUserId,
            ReporterEmail = string.IsNullOrWhiteSpace(reporterEmail) ? null : reporterEmail.Trim().ToLowerInvariant(),
            Category = category,
            Details = trimmedDetails,
            EvidenceUrl = cleanUrl,
            ReferenceNumber = reference,
            Status = ModerationReportStatus.Open,
            ReportedAtUtc = utcNow
        };
    }

    public Result ResolveByTakedown(Guid moderatorId, string? note, DateTime utcNow)
    {
        if (Status is ModerationReportStatus.ResolvedTakedown or ModerationReportStatus.Dismissed)
        {
            return Result.Success();
        }

        Status = ModerationReportStatus.ResolvedTakedown;
        ReviewedBy = moderatorId;
        ReviewedAtUtc = utcNow;
        ResolutionNote = string.IsNullOrWhiteSpace(note) ? "Event taken down." : note.Trim();
        return Result.Success();
    }

    public Result Dismiss(Guid moderatorId, string note, DateTime utcNow)
    {
        if (Status is ModerationReportStatus.ResolvedTakedown or ModerationReportStatus.Dismissed)
        {
            return Result.Failure(ModerationErrors.ReportAlreadyClosed);
        }

        Status = ModerationReportStatus.Dismissed;
        ReviewedBy = moderatorId;
        ReviewedAtUtc = utcNow;
        ResolutionNote = string.IsNullOrWhiteSpace(note) ? "No violation found." : note.Trim();
        return Result.Success();
    }
}

public interface IModerationReportRepository
{
    Task<ModerationReport?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ModerationReport>> GetOpenForEventAsync(Guid eventId, CancellationToken cancellationToken = default);

    void Insert(ModerationReport report);
}
