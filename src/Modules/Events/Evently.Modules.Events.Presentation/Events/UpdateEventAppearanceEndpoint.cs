using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Events.UpdateEventAppearance;
using Evently.Modules.Events.Domain.Events;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Events;

internal sealed class UpdateEventAppearanceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("events/{id:guid}/appearance", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                if (!Enum.TryParse(request.Layout, ignoreCase: true, out EventPageLayout layout) ||
                    !Enum.TryParse(request.Typeface, ignoreCase: true, out EventTypeface typeface) ||
                    !Enum.TryParse(request.Texture, ignoreCase: true, out EventTexture texture))
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status400BadRequest,
                        title: "Events.InvalidDesign",
                        detail: "Unknown layout, typeface or texture");
                }

                Result result = await sender.Send(new UpdateEventAppearanceCommand(
                    actor.Id,
                    id,
                    layout,
                    typeface,
                    texture,
                    request.AccentColor,
                    request.BackgroundColor,
                    request.ForegroundColor,
                    request.Tagline,
                    request.HeroBannerUrl));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Events)
            .WithName("Update Event Appearance")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithSummary("Sets the visual identity of an event page")
            .WithDescription("Layout (Poster, Cinematic, Editorial, Split), typeface (Grotesk, Serif, Mono, Condensed), texture (Grain, None, Halftone, Grid), palette (accent + background/text pair, contrast-checked to WCAG AA), tagline and hero image. Display-only; not propagated to other modules.");
    }

    internal sealed record Request(
        string Layout,
        string Typeface,
        string Texture,
        string? AccentColor,
        string? BackgroundColor,
        string? ForegroundColor,
        string? Tagline,
        string? HeroBannerUrl);
}
