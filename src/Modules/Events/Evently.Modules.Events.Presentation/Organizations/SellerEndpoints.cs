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
                    request.VatRegistered,
                    request.TimeZone));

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
        bool VatRegistered,
        string? TimeZone);
}

internal sealed class AcceptSellerAgreementEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/seller/agreement", async (Guid id, Request request, HttpContext http, ICurrentActor actor, ISender sender) =>
            {
                // Evidence of acceptance: the real client address (trusted proxies only, see ForwardedHeaders) and client.
                // Behind the gateway this is the forwarded client address; IPv4 clients arrive IPv6-mapped.
                System.Net.IPAddress? remote = http.Connection.RemoteIpAddress;
                string? ip = remote is { IsIPv4MappedToIPv6: true } ? remote.MapToIPv4().ToString() : remote?.ToString();
                string? userAgent = http.Request.Headers.UserAgent.ToString();
                Result result = await sender.Send(new AcceptSellerAgreementCommand(actor.Id, id, request.Version, request.TextSha256, ip, userAgent));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Accept Seller Agreement")
            .WithSummary("An owner accepts the current seller agreement for the organization");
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
            .WithSummary("The current seller agreement text, version and SHA-256 an acceptance must quote");
    }
}
