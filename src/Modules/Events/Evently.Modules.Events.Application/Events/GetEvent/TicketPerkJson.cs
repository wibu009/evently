using System.Text.Json;

namespace Evently.Modules.Events.Application.Events.GetEvent;

/// <summary>Reads the perks JSON column EF Core writes for <c>TicketType.Perks</c> (PascalCase, enum as number).</summary>
internal static class TicketPerkJson
{
    private sealed record Row(int Kind, string Title, string? Detail, string? ImageUrl);

    internal static IEnumerable<TicketPerkResponse> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        List<Row>? rows = JsonSerializer.Deserialize<List<Row>>(json);

        return rows?.Select(r => new TicketPerkResponse(r.Kind == 1 ? "Gift" : "Perk", r.Title, r.Detail, r.ImageUrl)) ?? [];
    }
}
