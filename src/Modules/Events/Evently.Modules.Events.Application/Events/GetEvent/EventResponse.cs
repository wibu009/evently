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
    string? VenueMapUrl,
    string SurfaceStyle,
    string CornerStyle,
    string OrnamentStyle,
    string HeadlineStyle,
    string? DarkAccentColor,
    string? DarkBackgroundColor,
    string? DarkForegroundColor,
    string Currency,
    string RefundPolicy)
{
    public List<TicketTypeResponse> TicketTypes { get; } = [];

    public List<EventImageResponse> Images { get; } = [];

    /// <summary>The page sections in page order; public reads carry only the visible ones.</summary>
    public List<EventContentBlockResponse> ContentBlocks { get; } = [];
}
