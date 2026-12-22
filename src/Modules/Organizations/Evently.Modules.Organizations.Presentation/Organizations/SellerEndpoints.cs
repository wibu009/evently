using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.Seller;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class GetSellerProfileEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/seller", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<SellerProfileResponse> result = await sender.Send(new GetSellerProfileQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get Organization Seller Profile")
            .WithSummary("Gets the seller of record details and seller agreement status");
    }
}

internal sealed class UpdateSellerProfileEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("organizations/{id:guid}/seller", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new UpdateSellerProfileCommand(
                    actor.Id,
                    id,
                    request.EntityType,
                    request.LegalName,
                    request.CountryCode,
                    request.TaxId,
                    request.Address,
                    request.BillingEmail,
                    request.VatRegistered,
                    request.TimeZone));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Organizations)
            .WithName("Update Organization Seller Profile")
            .WithSummary("Updates the legal seller details used for invoices and payouts");
    }

    internal sealed record Request(
        SellerEntityType EntityType,
        string LegalName,
        string CountryCode,
        string? TaxId,
        string Address,
        string BillingEmail,
        bool VatRegistered,
        string? TimeZone = null);
}

internal sealed class AcceptSellerAgreementEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/seller/agreement", async (Guid id, Request request, HttpContext http, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new AcceptSellerAgreementCommand(
                    actor.Id,
                    id,
                    request.Version,
                    request.TextSha256,
                    http.Connection.RemoteIpAddress?.ToString(),
                    http.Request.Headers.UserAgent.FirstOrDefault()));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Accept Seller Agreement")
            .WithSummary("Records owner acceptance of the current Evently seller agreement");
    }

    internal sealed record Request(string Version, string? TextSha256);
}

internal sealed class GetSellerAgreementEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("seller-agreement", async (ISender sender) =>
            {
                Result<SellerAgreementResponse> result = await sender.Send(new GetSellerAgreementQuery());

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get Seller Agreement")
            .WithSummary("Returns the current Evently seller agreement clauses and hash");
    }
}
