using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Payments.Application.Payments.Connections;
using Evently.Modules.Payments.Domain.Payments;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Payments.Presentation.Payments;

internal sealed class GetPaymentConnectionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/payment-connections", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<IReadOnlyList<PaymentConnectionResponse>> result = await sender.Send(
                    new GetOrganizationPaymentConnectionsQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Payments)
            .WithName("Get Organization Payment Connections")
            .WithSummary("Lists the organization's configured payment gateways (secrets are never returned)");
    }
}

internal sealed class CreatePaymentConnectionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/payment-connections", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result<PaymentConnectionResponse> result = await sender.Send(new CreatePaymentConnectionCommand(
                    actor.Id,
                    id,
                    request.Provider,
                    request.Mode,
                    request.DisplayLabel,
                    request.SupportedCurrencies,
                    request.Credentials));

                return result.Match(
                    c => Results.Created($"/organizations/{id}/payment-connections/{c.Id}", c),
                    ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Payments)
            .WithName("Create Payment Connection")
            .WithSummary("Connects and dry-run verifies an organizer payment gateway (owners only)");
    }

    internal sealed record Request(
        PaymentConnectionProvider Provider,
        PaymentConnectionMode Mode,
        string DisplayLabel,
        IReadOnlyList<string> SupportedCurrencies,
        GatewayCredentialsInput Credentials);
}

internal sealed class RotatePaymentConnectionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/payment-connections/{connectionId:guid}/rotate", async (
                Guid id,
                Guid connectionId,
                Request request,
                ICurrentActor actor,
                ISender sender) =>
            {
                Result<PaymentConnectionResponse> result = await sender.Send(new RotatePaymentConnectionCommand(
                    actor.Id,
                    id,
                    connectionId,
                    request.Credentials));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Payments)
            .WithName("Rotate Payment Connection")
            .WithSummary("Rotates gateway API keys with a 24-hour dual webhook secret overlap");
    }

    internal sealed record Request(GatewayCredentialsInput Credentials);
}

internal sealed class VerifyPaymentConnectionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/payment-connections/{connectionId:guid}/verify", async (
                Guid id,
                Guid connectionId,
                ICurrentActor actor,
                ISender sender) =>
            {
                Result<PaymentConnectionResponse> result = await sender.Send(
                    new VerifyPaymentConnectionCommand(actor.Id, id, connectionId));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Payments)
            .WithName("Verify Payment Connection")
            .WithSummary("Re-runs live credential verification for an existing gateway connection");
    }
}

internal sealed class DisablePaymentConnectionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("organizations/{id:guid}/payment-connections/{connectionId:guid}", async (
                Guid id,
                Guid connectionId,
                ICurrentActor actor,
                ISender sender) =>
            {
                Result result = await sender.Send(new DisablePaymentConnectionCommand(actor.Id, id, connectionId));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Payments)
            .WithName("Disable Payment Connection")
            .WithSummary("Disables an organizer payment gateway connection");
    }
}
