using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Common.Security;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Evently.Console.Api.Security;

internal static class SecurityTags
{
    public const string Security = "Security";
}

internal sealed class GetMySecurityEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/security/me", async (
                ICurrentActor actor, StaffSecurityStore store, IOptions<ConsoleOptions> options, CancellationToken cancellationToken) =>
            {
                AccessUsage usage = await store.GetUsageAsync(actor.Id, cancellationToken);
                DataProtectionOptions limits = options.Value.DataProtection;

                return Results.Ok(new Response(
                    actor.Id, usage.Reveals, limits.DailyReveals, usage.Exports, limits.DailyExports, limits.ExportApprovalRequired));
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(SecurityTags.Security)
            .WithName("Get My Security")
            .WithSummary("The caller's id and what is left of the daily limits for personal data");
    }

    internal sealed record Response(Guid StaffId, int RevealsUsed, int RevealsLimit, int ExportsUsed, int ExportsLimit, bool ExportApprovalRequired);
}

internal sealed class GetSecurityLogEndpoint : IConsoleEndpoint
{
    private const int PageSize = 50;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/security/log", async (StaffSecurityStore store, CancellationToken cancellationToken, int page = 1) =>
                Results.Ok(await store.GetLogAsync(Math.Clamp(page, 1, 10_000), PageSize, cancellationToken)))
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(SecurityTags.Security)
            .WithName("Get Security Log")
            .WithSummary("Who accessed which personal data and why, newest first");
    }
}

internal sealed class GetStaffEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/security/staff", async (StaffSecurityStore store, CancellationToken cancellationToken) =>
                Results.Ok(await store.GetStaffAsync(cancellationToken)))
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(SecurityTags.Security)
            .WithName("Get Staff Accounts")
            .WithSummary("Staff accounts that signed in to the Console, with their lock state");
    }
}

/// <summary>
/// Deliberately without a recent sign-in: when an account is being abused, locking it must not wait for a one-time code.
/// Locking takes access away and never grants any.
/// </summary>
internal sealed class LockStaffEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("console/security/staff/{id:guid}/lock", async (
                Guid id, StaffLockRequest request, ICurrentActor actor, StaffSecurityStore store, SecurityAlerts alerts, HttpContext http) =>
            {
                if (PersonalDataAccessMiddleware.NormalizeReason(request.Reason) is not { } reason)
                {
                    return ApiResults.Problem(Result.Failure(StaffSecurityErrors.ReasonRequired));
                }

                Result result = await store.LockStaffAsync(actor.Id, id, reason, http.Connection.RemoteIpAddress?.ToString(), http.RequestAborted);
                if (result.IsSuccess)
                {
                    await alerts.SendAsync("Staff account locked", $"Locked account: {id}\nLocked by: {actor.Id}\nReason: {reason}");
                }

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(SecurityTags.Security)
            .WithName("Lock Staff Account")
            .WithSummary("Locks a staff account immediately and voids its export approvals");
    }
}

internal sealed class UnlockStaffEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("console/security/staff/{id:guid}/unlock", async (
                Guid id, StaffLockRequest request, ICurrentActor actor, StaffSecurityStore store, SecurityAlerts alerts, HttpContext http) =>
            {
                if (PersonalDataAccessMiddleware.NormalizeReason(request.Reason) is not { } reason)
                {
                    return ApiResults.Problem(Result.Failure(StaffSecurityErrors.ReasonRequired));
                }

                Result result = await store.UnlockStaffAsync(actor.Id, id, reason, http.Connection.RemoteIpAddress?.ToString(), http.RequestAborted);
                if (result.IsSuccess)
                {
                    await alerts.SendAsync("Staff account unlocked", $"Unlocked account: {id}\nUnlocked by: {actor.Id}\nReason: {reason}");
                }

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(SecurityTags.Security)
            .WithName("Unlock Staff Account")
            .WithSummary("Unlocks another member of staff's account");
    }
}

internal sealed record StaffLockRequest(string? Reason);

internal sealed class GetExportApprovalsEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/security/approvals", async (StaffSecurityStore store, CancellationToken cancellationToken) =>
                Results.Ok(await store.GetApprovalsAsync(cancellationToken)))
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(SecurityTags.Security)
            .WithName("Get Export Approvals")
            .WithSummary("Open export requests and approvals that were not used yet");
    }
}

internal sealed class RequestExportApprovalEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("console/security/approvals", async (
                Request request, ICurrentActor actor, StaffSecurityStore store, SecurityAlerts alerts, EndpointDataSource endpoints, HttpContext http) =>
            {
                if (PersonalDataAccessMiddleware.NormalizeReason(request.Reason) is not { } reason)
                {
                    return ApiResults.Problem(Result.Failure(StaffSecurityErrors.ReasonRequired));
                }

                // The scope and its parameters come from the endpoints themselves, so only a real export can be asked for.
                PersonalDataAccessMetadata? export = endpoints.Endpoints
                    .Select(e => e.Metadata.GetMetadata<PersonalDataAccessMetadata>())
                    .FirstOrDefault(m => m?.Kind == PersonalDataAccessKind.Export && m.Scope == request.Scope);
                if (export is null)
                {
                    return ApiResults.Problem(Result.Failure(StaffSecurityErrors.UnknownScope));
                }

                Dictionary<string, string> given = request.Parameters ?? [];
                if (!export.ResourceParameters.All(p => given.TryGetValue(p, out string? value) && !string.IsNullOrWhiteSpace(value)) ||
                    PersonalDataAccessMiddleware.FormatResource(export.ResourceParameters.Select(p => new KeyValuePair<string, string>(p, given[p]))) is not { } resource)
                {
                    return ApiResults.Problem(Result.Failure(StaffSecurityErrors.InvalidResource));
                }

                var attempt = new AccessAttempt(
                    actor.Id, PersonalDataAccessKind.Export, export.Scope, resource, reason, http.Connection.RemoteIpAddress?.ToString());
                Guid id = await store.RequestApprovalAsync(attempt, http.RequestAborted);
                await alerts.SendAsync("Export approval requested", attempt);

                return Results.Ok(new Response(id));
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(SecurityTags.Security)
            .WithName("Request Export Approval")
            .WithSummary("Asks another member of staff to approve one export");
    }

    internal sealed record Request(string? Scope, Dictionary<string, string>? Parameters, string? Reason);

    internal sealed record Response(Guid Id);
}

internal sealed class DecideExportApprovalEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        Map(app, "approve", "Approve Export", "Approves another member of staff's export: one file, one use, short-lived", approve: true);
        Map(app, "reject", "Reject Export", "Rejects another member of staff's export request", approve: false);
    }

    private static void Map(IEndpointRouteBuilder app, string verb, string name, string summary, bool approve) =>
        app.MapPut($"console/security/approvals/{{id:guid}}/{verb}", async (Guid id, ICurrentActor actor, StaffSecurityStore store, HttpContext http) =>
            {
                Result result = await store.DecideApprovalAsync(
                    actor.Id, id, approve, http.Connection.RemoteIpAddress?.ToString(), http.RequestAborted);

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(SecurityTags.Security)
            .WithName(name)
            .WithSummary(summary);
}
