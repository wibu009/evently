#pragma warning disable CA1054 // Optional evidence URL validated as absolute http(s) at the domain boundary.

using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using System.Security.Claims;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Moderation;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Moderation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Moderation;

internal sealed class GetPublishAttestationPolicyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("events/publish-attestation", () => Results.Ok(new Response(
                EventPublishAttestationPolicy.CurrentVersion,
                EventPublishAttestationPolicy.TextSha256,
                EventPublishAttestationPolicy.Clauses)))
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Events)
            .WithName("Get Publish Attestation Policy")
            .WithSummary("Current legal/permit attestation text and SHA-256 hash required when publishing events");
    }

    internal sealed record Response(string Version, string TextSha256, IReadOnlyList<PublishAttestationClause> Clauses);
}

internal sealed class SubmitModerationReportEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("events/{id:guid}/reports", async (
                Guid id,
                Request request,
                ClaimsPrincipal user,
                ISender sender) =>
            {
                Guid? reporterId = user.Identity?.IsAuthenticated == true &&
                                   Guid.TryParse(user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier), out Guid parsedId)
                    ? parsedId
                    : null;

                string? email = request.ReporterEmail;
                if (string.IsNullOrWhiteSpace(email) && user.Identity?.IsAuthenticated == true)
                {
                    email = user.FindFirstValue("email") ?? user.FindFirstValue(ClaimTypes.Email);
                }

                Result<SubmitModerationReportResponse> result = await sender.Send(new SubmitModerationReportCommand(
                    id,
                    reporterId,
                    email,
                    request.Category,
                    request.Details,
                    request.EvidenceUrl));

                return result.Match(
                    r => Results.Created($"/console/reports/{r.Id}", r),
                    ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .AllowAnonymous()
            .WithTags(Tags.Events)
            .WithName("Report Event")
            .WithSummary("Public notice-and-takedown reporting endpoint for policy, copyright, or legal concerns");
    }

    internal sealed record Request(
        ModerationReportCategory Category,
        string Details,
        string? EvidenceUrl,
        string? ReporterEmail);
}

internal sealed class GetModerationQueueEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/reports", async (string? status, string? category, ISender sender) =>
            {
                Result<ModerationQueueResponse> result = await sender.Send(new GetModerationQueueQuery(status, category));
                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(Tags.Console)
            .WithName("Get Moderation Queue")
            .WithSummary("Lists compliance reports with SLA elapsed time and flagged events (Evently staff)");
    }
}

internal sealed class DismissModerationReportEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("console/reports/{id:guid}/dismiss", async (
                Guid id,
                Request request,
                ICurrentActor actor,
                ISender sender) =>
            {
                Result result = await sender.Send(new DismissModerationReportCommand(actor.Id, id, request.Note));
                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(Tags.Console)
            .WithName("Dismiss Moderation Report")
            .WithSummary("Closes a report without takedown (Evently staff)");
    }

    internal sealed record Request(string Note);
}

internal sealed class TakedownEventEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("console/events/{id:guid}/takedown", async (
                Guid id,
                Request request,
                HttpContext http,
                ICurrentActor actor,
                ISender sender) =>
            {
                string? ip = http.Connection.RemoteIpAddress?.ToString();
                Result result = await sender.Send(new TakedownEventCommand(
                    actor.Id,
                    id,
                    request.ReasonCode,
                    request.PublicNotice,
                    request.LegalBasisRef,
                    request.ReportId,
                    request.SuspendOrganization,
                    request.BlacklistIdentities,
                    ip));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Console)
            .WithName("Takedown Event")
            .WithSummary("Removes a listing, locks it under legal hold, and halts downstream ticket sales (Evently staff)");
    }

    internal sealed record Request(
        string ReasonCode,
        string PublicNotice,
        string? LegalBasisRef,
        Guid? ReportId = null,
        bool SuspendOrganization = false,
        bool BlacklistIdentities = false);
}

internal sealed class ClearEventFlagEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("console/events/{id:guid}/clear-flag", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new ClearEventFlagCommand(actor.Id, id));
                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(Tags.Console)
            .WithName("Clear Event Flag")
            .WithSummary("Marks a screened flagged event as reviewed (Evently staff)");
    }
}

internal sealed class GetEventEvidenceBundleEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/events/{id:guid}/evidence", async (Guid id, ISender sender) =>
            {
                Result<EvidenceBundleResponse> result = await sender.Send(new GetEventEvidenceBundleQuery(id));
                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Export)
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequirePersonalDataAccess(PersonalDataAccessKind.Export, "event-evidence", "id")
            .WithTags(Tags.Console)
            .WithName("Get Event Evidence Bundle")
            .WithSummary("Exports immutable agreements, attestations, revisions, reports, and audit logs for an event");
    }
}

internal sealed class RevealModerationReporterEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/reports/{id:guid}/reporter", async (Guid id, ISender sender) =>
            {
                Result<ModerationReporterResponse> result = await sender.Send(new GetModerationReporterQuery(id));
                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequirePersonalDataAccess(PersonalDataAccessKind.Reveal, "report-reporter", "id")
            .WithTags(Tags.Console)
            .WithName("Reveal Moderation Reporter")
            .WithSummary("The reporter's email in full; needs a reason and is logged (Evently staff)");
    }
}
