#pragma warning disable CA1054 // Image URLs are transported as validated strings by design (JSON DTOs, validated as absolute http(s) at the boundary).

namespace Evently.Modules.Events.Application.Events.GetEvent;

public sealed record EventResponse(
    Guid Id,
    Guid OrganizationId,
    string OrganizerName,
    string OrganizerSlug,
    Guid CategoryId,
    string Title,
    string Description,
    string Location,
    DateTime StartAtUtc,
    DateTime? EndAtUtc,
    string Status,
    string? HeroBannerUrl,
    string? AccentColor,
    string Layout,
    string Typeface,
    string Texture,
    string? BackgroundColor,
    string? ForegroundColor,
    string? Tagline,
    string? VenueName,
    double? Latitude,
    double? Longitude,
    string? VenueMapUrl)
{
    public List<TicketTypeResponse> TicketTypes { get; } = [];

    public List<EventImageResponse> Images { get; } = [];
}

