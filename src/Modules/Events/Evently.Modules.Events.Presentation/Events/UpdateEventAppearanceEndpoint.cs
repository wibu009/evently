using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Presentation.Design;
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
                if (!DesignEnumParser.TryParseRequired(request.Layout, out EventPageLayout layout) ||
                    !DesignEnumParser.TryParseRequired(request.Typeface, out EventTypeface typeface) ||
                    !DesignEnumParser.TryParseRequired(request.Texture, out EventTexture texture) ||
                    !DesignEnumParser.TryParseOptional(request.SurfaceStyle, EventSurfaceStyle.Poster, out EventSurfaceStyle surfaceStyle) ||
                    !DesignEnumParser.TryParseOptional(request.CornerStyle, EventCornerStyle.Rounded, out EventCornerStyle cornerStyle) ||
                    !DesignEnumParser.TryParseOptional(request.OrnamentStyle, EventOrnamentStyle.None, out EventOrnamentStyle ornamentStyle) ||
                    !DesignEnumParser.TryParseOptional(request.HeadlineStyle, EventHeadlineStyle.Uppercase, out EventHeadlineStyle headlineStyle))
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status400BadRequest,
                        title: "Events.InvalidDesign",
                        detail: "Unknown layout, typeface, texture, surface, corner, ornament, or headline option");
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
                    request.HeroBannerUrl,
                    surfaceStyle,
                    cornerStyle,
                    ornamentStyle,
                    headlineStyle,
                    request.DarkAccentColor,
                    request.DarkBackgroundColor,
                    request.DarkForegroundColor));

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
            .WithDescription("Layout, typeface, texture, surface, corner, ornament, headline style, light & dark palettes (contrast-checked to WCAG AA), tagline and hero image. Display-only; not propagated to other modules.");
    }

    internal sealed record Request(
        string Layout,
        string Typeface,
        string Texture,
        string? AccentColor,
        string? BackgroundColor,
        string? ForegroundColor,
        string? Tagline,
        string? HeroBannerUrl,
        string? SurfaceStyle = null,
        string? CornerStyle = null,
        string? OrnamentStyle = null,
        string? HeadlineStyle = null,
        string? DarkAccentColor = null,
        string? DarkBackgroundColor = null,
        string? DarkForegroundColor = null);
}
