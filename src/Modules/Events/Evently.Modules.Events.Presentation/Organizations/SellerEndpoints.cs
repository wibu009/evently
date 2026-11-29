using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Organizations.Seller;
using Evently.Modules.Events.Domain.Organizations;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Organizations;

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
            .WithName("Get Seller Profile")
            .WithSummary("The seller of record's legal details and seller agreement status");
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
                    request.VatRegistered));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Update Seller Profile")
            .WithSummary("Sets the legal seller of the organization's tickets (owners and finance)");
    }

    internal sealed record Request(
        SellerEntityType EntityType,
        string LegalName,
        string CountryCode,
        string? TaxId,
        string Address,
        string BillingEmail,
        bool VatRegistered);
}

internal sealed class AcceptSellerAgreementEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/seller/agreement", async (Guid id, Request request, HttpContext http, ICurrentActor actor, ISender sender) =>
            {
                // Evidence of acceptance: the client address as seen by the API (behind a proxy, configure forwarded headers).
                string? ip = http.Connection.RemoteIpAddress?.ToString();
                Result result = await sender.Send(new AcceptSellerAgreementCommand(actor.Id, id, request.Version, ip));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Accept Seller Agreement")
            .WithSummary("An owner accepts the current seller agreement for the organization");
    }

    internal sealed record Request(string Version);
}
