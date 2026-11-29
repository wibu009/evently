using System.Globalization;
using System.Text.RegularExpressions;
using Evently.Common.Domain;

#pragma warning disable CA1054 // Organizer-supplied URLs arrive as strings and are parsed/normalised here.

namespace Evently.Modules.Events.Domain.Events;

/// <summary>How the event page is composed.</summary>
public enum EventPageLayout
{
    /// <summary>Gig poster: artwork beside a big title block.</summary>
    Poster = 0,

    /// <summary>Full-bleed hero (image or video) with the title over it.</summary>
    Cinematic = 1,

    /// <summary>Magazine style: oversized title, then the artwork.</summary>
    Editorial = 2,

    /// <summary>Half artwork, half information, edge to edge.</summary>
    Split = 3
}

public enum EventTypeface
{
    Grotesk = 0,
    Serif = 1,
    Mono = 2,
    Condensed = 3
}

public enum EventTexture
{
    Grain = 0,
    None = 1,
    Halftone = 2,
    Grid = 3
}

/// <summary>An event page's visual identity, validated as a whole.</summary>
public sealed partial record EventPageDesign(
    EventPageLayout Layout,
    EventTypeface Typeface,
    EventTexture Texture,
    string? AccentColor,
    string? BackgroundColor,
    string? ForegroundColor,
    string? Tagline,
    string? HeroBannerUrl)
{
    public const int MaxTaglineLength = 140;

    /// <summary>WCAG AA for normal text.</summary>
    public const double MinimumContrast = 4.5;

    public Result<EventPageDesign> Normalize()
    {
        string? accent = NormalizeColor(AccentColor);
        string? background = NormalizeColor(BackgroundColor);
        string? foreground = NormalizeColor(ForegroundColor);

        if ((AccentColor is { Length: > 0 } && accent is null) ||
            (BackgroundColor is { Length: > 0 } && background is null) ||
            (ForegroundColor is { Length: > 0 } && foreground is null))
        {
            return Result.Failure<EventPageDesign>(EventErrors.InvalidAccentColor);
        }

        // A custom palette must stay readable: both colors or neither, with enough contrast.
        if ((background is null) != (foreground is null))
        {
            return Result.Failure<EventPageDesign>(EventErrors.IncompletePalette);
        }

        if (background is not null && ContrastRatio(background, foreground!) < MinimumContrast)
        {
            return Result.Failure<EventPageDesign>(EventErrors.UnreadablePalette(ContrastRatio(background, foreground!)));
        }

        string? tagline = string.IsNullOrWhiteSpace(Tagline) ? null : Tagline.Trim();
        if (tagline is { Length: > MaxTaglineLength })
        {
            return Result.Failure<EventPageDesign>(EventErrors.TaglineTooLong(MaxTaglineLength));
        }

        string? hero = null;
        if (!string.IsNullOrWhiteSpace(HeroBannerUrl))
        {
            Result<MediaSource> media = EventMedia.Parse(HeroBannerUrl, EventMediaKind.Image);
            if (media.IsFailure)
            {
                return Result.Failure<EventPageDesign>(media.Error);
            }

            hero = media.Value.Url;
        }

        return this with
        {
            AccentColor = accent,
            BackgroundColor = background,
            ForegroundColor = foreground,
            Tagline = tagline,
            HeroBannerUrl = hero
        };
    }

    public static double ContrastRatio(string hexA, string hexB)
    {
        double a = RelativeLuminance(hexA);
        double b = RelativeLuminance(hexB);

        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static string? NormalizeColor(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return HexColor().IsMatch(value.Trim()) ? value.Trim().ToUpperInvariant() : null;
    }

    private static double RelativeLuminance(string hex)
    {
        double Channel(int offset)
        {
            double c = int.Parse(hex.AsSpan(offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColor();
}
