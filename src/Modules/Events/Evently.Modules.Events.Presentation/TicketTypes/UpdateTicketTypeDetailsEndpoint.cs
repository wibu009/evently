using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDetails;
using Evently.Modules.Events.Domain.TicketTypes;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.TicketTypes;

internal sealed class UpdateTicketTypeDetailsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("ticket-types/{id:guid}/details", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                List<TicketPerkInput> perks = [];
                foreach (PerkRequest perk in request.Perks ?? [])
                {
                    if (!Enum.TryParse(perk.Kind, ignoreCase: true, out TicketPerkKind kind))
                    {
                        return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "TicketTypes.InvalidPerkKind", detail: "Perk kind must be Perk or Gift");
                    }

                    perks.Add(new TicketPerkInput(kind, perk.Title, perk.Detail, perk.ImageUrl));
                }

                Result result = await sender.Send(new UpdateTicketTypeDetailsCommand(
                    actor.Id,
                    id,
                    request.Description,
                    request.Zone,
                    request.CompareAtPrice,
                    request.MaxPerOrder ?? 10,
                    perks));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.TicketTypes)
            .WithName("Update Ticket Type Details")
            .WithSummary("Description, zone, compare-at price, per-order limit and perks & gifts of a tier");
    }

#pragma warning disable CA1054, CA1056
    internal sealed record Request(string? Description, string? Zone, decimal? CompareAtPrice, int? MaxPerOrder, IReadOnlyList<PerkRequest>? Perks);

    internal sealed record PerkRequest(string Kind, string Title, string? Detail, string? ImageUrl);
#pragma warning restore CA1054, CA1056
}
