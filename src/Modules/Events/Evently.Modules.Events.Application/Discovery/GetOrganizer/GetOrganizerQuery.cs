using Evently.Common.Application.Messaging;

#pragma warning disable CA1054 // Organization URLs are transported as validated strings by design.

namespace Evently.Modules.Events.Application.Discovery.GetOrganizer;

/// <summary>Public organizer page: profile, visual identity, and what they have on sale.</summary>
public sealed record GetOrganizerQuery(string Slug) : IQuery<OrganizerResponse>;

public sealed record OrganizerResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    bool Verified,
    int UpcomingEvents,
    decimal TicketsSold,
    string Layout,
    string Typeface,
    string Texture,
    string SurfaceStyle,
    string CornerStyle,
    string OrnamentStyle,
    string HeadlineStyle,
    string EventListStyle,
    string? AccentColor,
    string? BackgroundColor,
    string? ForegroundColor,
    string? DarkAccentColor,
    string? DarkBackgroundColor,
    string? DarkForegroundColor,
    string? Tagline,
    string? HeroBannerUrl,
    string? LogoUrl,
    string? WebsiteUrl,
    string? Location);
