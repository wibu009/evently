using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Presentation.Design;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.UpdateOrganizationAppearance;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

#pragma warning disable CA1054 // Organization URLs arrive as strings and are validated by the domain.

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class UpdateOrganizationAppearanceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("organizations/{id:guid}/appearance", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                if (!DesignEnumParser.TryParseRequired(request.Layout, out EventPageLayout layout) ||
                    !DesignEnumParser.TryParseRequired(request.Typeface, out EventTypeface typeface) ||
                    !DesignEnumParser.TryParseRequired(request.Texture, out EventTexture texture) ||
                    !DesignEnumParser.TryParseOptional(request.SurfaceStyle, EventSurfaceStyle.Poster, out EventSurfaceStyle surfaceStyle) ||
                    !DesignEnumParser.TryParseOptional(request.CornerStyle, EventCornerStyle.Rounded, out EventCornerStyle cornerStyle) ||
                    !DesignEnumParser.TryParseOptional(request.OrnamentStyle, EventOrnamentStyle.None, out EventOrnamentStyle ornamentStyle) ||
                    !DesignEnumParser.TryParseOptional(request.HeadlineStyle, EventHeadlineStyle.Uppercase, out EventHeadlineStyle headlineStyle) ||
                    !DesignEnumParser.TryParseOptional(request.EventListStyle, OrganizationEventListStyle.Grid, out OrganizationEventListStyle eventListStyle))
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status400BadRequest,
                        title: "Events.InvalidDesign",
                        detail: "Unknown layout, typeface, texture, surface, corner, ornament, headline, or event-list option");
                }

                Result result = await sender.Send(new UpdateOrganizationAppearanceCommand(
                    actor.Id,
                    id,
                    layout,
                    typeface,
                    texture,
                    surfaceStyle,
                    cornerStyle,
                    ornamentStyle,
                    headlineStyle,
                    eventListStyle,
                    request.AccentColor,
                    request.BackgroundColor,
                    request.ForegroundColor,
                    request.DarkAccentColor,
                    request.DarkBackgroundColor,
                    request.DarkForegroundColor,
                    request.Tagline,
                    request.HeroBannerUrl,
                    request.LogoUrl,
                    request.WebsiteUrl,
                    request.Location));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Update Organization Appearance")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Sets the visual identity of the organization's public showcase page (owners)");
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
        string? LogoUrl = null,
        string? WebsiteUrl = null,
        string? Location = null,
        string? SurfaceStyle = null,
        string? CornerStyle = null,
        string? OrnamentStyle = null,
        string? HeadlineStyle = null,
        string? EventListStyle = null,
        string? DarkAccentColor = null,
        string? DarkBackgroundColor = null,
        string? DarkForegroundColor = null);
}
