using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Revenue.FeeAccounts;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Revenue;

internal sealed class GetOrganizationFeeAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/fee-account", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<OrganizationFeeAccountOverviewResponse> result = await sender.Send(
                    new GetOrganizationFeeAccountQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags("Revenue")
            .WithName("Get Organization Fee Account")
            .WithSummary("Platform fee balances, prepaid credits, and settlement history");
    }
}

internal sealed class TopUpFeeCreditsEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("console/organizations/{id:guid}/fee-credits", async (
                Guid id,
                Request request,
                ICurrentActor actor,
                ISender sender) =>
            {
                Result<FeeAccountResponse> result = await sender.Send(
                    new TopUpFeeCreditsCommand(actor.Id, id, request.Currency, request.Amount, request.Reference));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags("Console")
            .WithName("Top Up Fee Credits")
            .WithSummary("Records prepaid platform fee credits once the seller's payment to Evently arrived (Evently staff)");
    }

    internal sealed record Request(string Currency, decimal Amount, string Reference);
}

internal sealed class GetPlatformFeeAccountsEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/fee-accounts", async (bool? onlyOverdue, ISender sender) =>
            {
                Result<IReadOnlyList<PlatformFeeAccountSummaryResponse>> result = await sender.Send(
                    new GetPlatformFeeAccountsQuery(onlyOverdue ?? false));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags("Console")
            .WithName("Get Platform Fee Accounts")
            .WithSummary("Lists organization fee accounts and overdue balances (Evently staff)");
    }
}

internal sealed class RecordFeeSettlementEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("console/organizations/{id:guid}/fee-settlements", async (
                Guid id,
                Request request,
                ICurrentActor actor,
                ISender sender) =>
            {
                Result<FeeAccountResponse> result = await sender.Send(
                    new RecordFeeSettlementCommand(actor.Id, id, request.Currency, request.Amount, request.Reference));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags("Console")
            .WithName("Record Fee Settlement")
            .WithSummary("Records an organizer's platform fee invoice settlement (Evently staff)");
    }

    internal sealed record Request(string Currency, decimal Amount, string Reference);
}
