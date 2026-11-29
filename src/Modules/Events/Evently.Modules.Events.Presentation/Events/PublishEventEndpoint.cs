using System.Text.Json;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Events.PublishEvent;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Events;

internal sealed class PublishEventEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("events/{id:guid}/publish", async (Guid id, HttpRequest httpRequest, ICurrentActor actor, ISender sender) =>
            {
                System.Net.IPAddress? remote = httpRequest.HttpContext.Connection.RemoteIpAddress;
                string? ip = remote is { IsIPv4MappedToIPv6: true } ? remote.MapToIPv4().ToString() : remote?.ToString();
                string? userAgent = httpRequest.Headers.UserAgent.ToString();

                PublishAttestationInput? attestation = null;
                if (httpRequest.ContentLength is > 0)
                {
                    try
                    {
                        Request? body = await httpRequest.ReadFromJsonAsync<Request>(httpRequest.HttpContext.RequestAborted);
                        if (body is not null && !string.IsNullOrWhiteSpace(body.AttestationVersion))
                        {
                            attestation = new PublishAttestationInput(
                                body.AttestationVersion,
                                body.AttestationHash ?? string.Empty,
                                body.PermitReference,
                                ip,
                                userAgent);
                        }
                    }
                    catch (JsonException)
                    {
                        return Results.BadRequest();
                    }
                }

                Result result = await sender.Send(new PublishEventCommand(actor.Id, id, attestation, ip));
                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Events)
            .WithName("Publish Event")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithSummary("Publishes an event by its ID")
            .WithDescription("Marks an event as published, recording an immutable revision and optional compliance attestation.");
    }

    internal sealed record Request(string? AttestationVersion, string? AttestationHash, string? PermitReference);
}
