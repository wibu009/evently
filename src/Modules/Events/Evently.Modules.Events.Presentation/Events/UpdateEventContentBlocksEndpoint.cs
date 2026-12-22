using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Design;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;
using Evently.Modules.Events.Domain.Events;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Events;

internal sealed class UpdateEventContentBlocksEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("events/{id:guid}/content-blocks", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                if (!TryMap(request.Blocks, out List<EventContentBlockInput> blocks))
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status400BadRequest,
                        title: EventContentErrors.InvalidBlock.Code,
                        detail: EventContentErrors.InvalidBlock.Description);
                }

                Result result = await sender.Send(new UpdateEventContentBlocksCommand(actor.Id, id, blocks));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Events)
            .WithName("Update Event Content Blocks")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Replaces the sections of an event page")
            .WithDescription("Line-up, schedule, speakers, sponsors, FAQ, entry rules and more, in page order. Hidden sections are only returned to the organizer. Text on a live page is screened again.");
    }

    private static bool TryMap(IReadOnlyList<BlockRequest?>? requested, out List<EventContentBlockInput> blocks)
    {
        blocks = [];
        if (requested is null || requested.Count > Event.MaxContentBlocks)
        {
            return false;
        }

        foreach (BlockRequest? block in requested)
        {
            if (block is null ||
                !DesignEnumParser.TryParseRequired(block.Kind, out EventBlockKind kind) ||
                !DesignEnumParser.TryParseOptional(block.Style, EventBlockStyle.Auto, out EventBlockStyle style) ||
                !DesignEnumParser.TryParseOptional(block.Tone, EventBlockTone.Plain, out EventBlockTone tone) ||
                block.Items?.Any(i => i is null) == true)
            {
                return false;
            }

            blocks.Add(new EventContentBlockInput(
                kind,
                style,
                tone,
                block.IsVisible,
                block.Heading,
                block.Body,
                [
                    .. (block.Items ?? []).Select(i => new EventContentItemInput(
                        i!.Title ?? string.Empty,
                        i.Subtitle,
                        i.Label,
                        i.Detail,
                        i.ImageUrl,
                        i.LinkUrl))
                ]));
        }

        return true;
    }

    internal sealed record Request(IReadOnlyList<BlockRequest?>? Blocks);

    internal sealed record BlockRequest(
        string? Kind,
        string? Style,
        string? Tone,
        bool IsVisible,
        string? Heading,
        string? Body,
        IReadOnlyList<ItemRequest?>? Items);

    internal sealed record ItemRequest(
        string? Title,
        string? Subtitle,
        string? Label,
        string? Detail,
        string? ImageUrl,
        string? LinkUrl);
}
