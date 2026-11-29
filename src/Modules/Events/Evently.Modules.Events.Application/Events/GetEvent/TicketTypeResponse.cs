#pragma warning disable CA1054, CA1056 // Image URLs are transported as validated strings by design (JSON DTOs, validated as absolute http(s) at the boundary).

namespace Evently.Modules.Events.Application.Events.GetEvent;

public sealed record TicketTypeResponse(
    Guid TicketTypeId,
    string Name,
    decimal Price,
    string Currency,
    decimal Quantity,
    string? Color,
    string? BackgroundImageUrl,
    string? Description,
    string? Zone,
    decimal? CompareAtPrice,
    int MaxPerOrder)
{
    public List<TicketPerkResponse> Perks { get; } = [];
}

public sealed record TicketPerkResponse(string Kind, string Title, string? Detail, string? ImageUrl);
