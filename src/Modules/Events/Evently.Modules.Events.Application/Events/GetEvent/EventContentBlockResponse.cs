using System.Text.Json;
using Evently.Modules.Events.Domain.Events;

#pragma warning disable CA1054, CA1056 // URLs are transported as validated strings by design (JSON DTOs).

namespace Evently.Modules.Events.Application.Events.GetEvent;

public sealed record EventContentBlockResponse(
    string Kind,
    string Style,
    string Tone,
    bool IsVisible,
    string? Heading,
    string? Body,
    IReadOnlyList<EventContentItemResponse> Items);

public sealed record EventContentItemResponse(
    string Title,
    string? Subtitle,
    string? Label,
    string? Detail,
    string? ImageUrl,
    string? LinkUrl);

/// <summary>Reads the JSON column EF Core writes for <c>Event.ContentBlocks</c> (PascalCase, enums as numbers).</summary>
internal static class EventContentBlockJson
{
    private sealed record Row(
        EventBlockKind Kind,
        EventBlockStyle Style,
        EventBlockTone Tone,
        bool IsVisible,
        string? Heading,
        string? Body,
        List<EventContentItemResponse>? Items);

    /// <param name="json">The stored document.</param>
    /// <param name="visibleOnly">True for public reads: hidden sections never leave the server.</param>
    internal static IEnumerable<EventContentBlockResponse> Parse(string? json, bool visibleOnly)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        List<Row>? rows = JsonSerializer.Deserialize<List<Row>>(json);

        return rows?
            .Where(r => r.IsVisible || !visibleOnly)
            .Select(r => new EventContentBlockResponse(
                r.Kind.ToString(),
                r.Style.ToString(),
                r.Tone.ToString(),
                r.IsVisible,
                r.Heading,
                r.Body,
                r.Items ?? [])) ?? [];
    }
}
