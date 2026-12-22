using System.Globalization;
using System.Text.RegularExpressions;

#pragma warning disable CA1054 // Organizer-supplied URLs arrive as strings and are parsed/normalised here.

namespace Evently.Common.Domain.Design;

/// <summary>How the event or organization page hero is composed.</summary>
public enum EventPageLayout
{
    Poster = 0,
    Cinematic = 1,
    Editorial = 2,
    Split = 3,
    Classical = 4,
    Gallery = 5,
    Brutalist = 6,
    Stage = 7
}

public enum EventTypeface
{
    Grotesk = 0,
    Serif = 1,
    Mono = 2,
    Condensed = 3,
    Imperial = 4,
    Editorial = 5,
    AvantGarde = 6,
    Kinetic = 7
}

public enum EventTexture
{
    Grain = 0,
    None = 1,
    Halftone = 2,
    Grid = 3,
    Paper = 4,
    ArtDeco = 5,
    Aurora = 6,
    Scanlines = 7
}

public enum EventSurfaceStyle
{
    Poster = 0,
    Classic = 1,
    Gallery = 2,
    Glass = 3,
    Brutal = 4
}

public enum EventCornerStyle
{
    Rounded = 0,
    Sharp = 1,
    Soft = 2,
    Arch = 3
}

public enum EventOrnamentStyle
{
    None = 0,
    Filigree = 1,
    Botanical = 2,
    Geometric = 3,
    Stamp = 4
}

public enum EventHeadlineStyle
{
    Uppercase = 0,
    TitleCase = 1,
    Italic = 2
}

public enum OrganizationEventListStyle
{
    Grid = 0,
    Lineup = 1,
    Editorial = 2
}

public enum EventMediaKind
{
    Image = 0,
    Video = 1,
    YouTube = 2,
    Vimeo = 3
}

/// <summary>A validated, normalised media reference.</summary>
public sealed record MediaSource(EventMediaKind Kind, string Url, string? ExternalId);

public static class PageDesignErrors
{
    public static readonly Error InvalidAccentColor = Error.Problem(
        "Events.InvalidAccentColor",
        "The accent color must be a hex color like #7C3AED");

    public static readonly Error InvalidDesign = Error.Problem(
        "Events.InvalidDesign",
        "Unknown layout, typeface, texture, surface, corner, ornament, or headline option");

    public static readonly Error InvalidMediaUrl = Error.Problem(
        "Events.InvalidMediaUrl",
        "Media must be an absolute http(s) URL (images, .mp4/.webm videos, YouTube or Vimeo links) of at most 500 characters");

    public static readonly Error IncompletePalette = Error.Problem(
        "Events.IncompletePalette",
        "A custom palette needs both a background and a text color");

    public static Error UnreadablePalette(double ratio) => Error.Problem(
        "Events.UnreadablePalette",
        $"Text on this background would be hard to read (contrast {ratio:0.0}:1, needs at least {EventPageDesign.MinimumContrast}:1)");

    public static Error TaglineTooLong(int max) =>
        Error.Problem("Events.TaglineTooLong", $"The tagline can be at most {max} characters");
}

/// <summary>
/// Turns an organizer-supplied URL into something safe to render. Embeds are reduced to a
/// provider video id (the page builds the iframe URL itself), so no arbitrary URL ever ends up
/// inside an iframe; everything else must be an absolute http(s) URL.
/// </summary>
public static partial class EventMedia
{
    public const int MaxUrlLength = 500;
    public const int MaxCaptionLength = 140;

    private static readonly string[] VideoExtensions = [".mp4", ".webm", ".mov", ".m4v"];

    [GeneratedRegex(@"^[A-Za-z0-9_-]{11}$")]
    private static partial Regex YouTubeId();

    [GeneratedRegex(@"^\d{6,12}$")]
    private static partial Regex VimeoId();

    public static Result<MediaSource> Parse(string? url, EventMediaKind? requestedKind = null)
    {
        if (!TryValidateHttpUri(url, out Uri? uri))
        {
            return Result.Failure<MediaSource>(PageDesignErrors.InvalidMediaUrl);
        }

        string host = uri.Host.ToLowerInvariant();

        string? youTube = YouTubeIdFrom(uri, host);
        if (youTube is not null)
        {
            if (requestedKind == EventMediaKind.Image)
            {
                return Result.Failure<MediaSource>(PageDesignErrors.InvalidMediaUrl);
            }

            return new MediaSource(EventMediaKind.YouTube, $"https://www.youtube.com/watch?v={youTube}", youTube);
        }

        string? vimeo = VimeoIdFrom(uri, host);
        if (vimeo is not null)
        {
            if (requestedKind == EventMediaKind.Image)
            {
                return Result.Failure<MediaSource>(PageDesignErrors.InvalidMediaUrl);
            }

            return new MediaSource(EventMediaKind.Vimeo, $"https://vimeo.com/{vimeo}", vimeo);
        }

        if (requestedKind is EventMediaKind.YouTube or EventMediaKind.Vimeo)
        {
            return Result.Failure<MediaSource>(PageDesignErrors.InvalidMediaUrl);
        }

        bool looksLikeVideo = VideoExtensions.Any(ext => uri.AbsolutePath.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
        EventMediaKind kind = requestedKind ?? (looksLikeVideo ? EventMediaKind.Video : EventMediaKind.Image);

        return new MediaSource(kind, uri.AbsoluteUri, null);
    }

    /// <summary>Validates an external http(s) link (e.g. an organization website URL).</summary>
    public static Result<string> ParseHttpUrl(string? url)
    {
        if (!TryValidateHttpUri(url, out Uri? uri))
        {
            return Result.Failure<string>(PageDesignErrors.InvalidMediaUrl);
        }

        return uri.AbsoluteUri;
    }

    private static bool TryValidateHttpUri(string? url, out Uri uri)
    {
        uri = null!;
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        string trimmed = url.Trim();
        if (trimmed.Length > MaxUrlLength ||
            trimmed.Any(c => char.IsControl(c) || char.IsWhiteSpace(c) || c is '<' or '>' or '"' or '\'' or '`'))
        {
            return false;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? parsed) ||
            (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp) ||
            !string.IsNullOrEmpty(parsed.UserInfo) ||
            parsed.HostNameType == UriHostNameType.Unknown ||
            string.IsNullOrWhiteSpace(parsed.Host))
        {
            return false;
        }

        uri = parsed;
        return true;
    }

    private static string? YouTubeIdFrom(Uri uri, string host)
    {
        string? candidate = host switch
        {
            "youtu.be" => uri.AbsolutePath.Trim('/'),
            "youtube.com" or "www.youtube.com" or "m.youtube.com" or "www.youtube-nocookie.com" => uri.AbsolutePath switch
            {
                "/watch" => QueryValue(uri, "v"),
                var path when path.StartsWith("/shorts/", StringComparison.Ordinal) => path["/shorts/".Length..],
                var path when path.StartsWith("/embed/", StringComparison.Ordinal) => path["/embed/".Length..],
                var path when path.StartsWith("/live/", StringComparison.Ordinal) => path["/live/".Length..],
                _ => null
            },
            _ => null
        };

        int cut = candidate?.IndexOfAny(['/', '?']) ?? -1;
        candidate = cut >= 0 ? candidate![..cut] : candidate;

        return candidate is not null && YouTubeId().IsMatch(candidate) ? candidate : null;
    }

    private static string? VimeoIdFrom(Uri uri, string host)
    {
        if (host is not ("vimeo.com" or "www.vimeo.com" or "player.vimeo.com"))
        {
            return null;
        }

        string candidate = uri.AbsolutePath.Replace("/video/", "/", StringComparison.Ordinal).Trim('/').Split('/')[0];

        return VimeoId().IsMatch(candidate) ? candidate : null;
    }

    private static string? QueryValue(Uri uri, string key)
    {
        foreach (string pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = pair.Split('=', 2);
            if (parts.Length == 2 && parts[0] == key)
            {
                return Uri.UnescapeDataString(parts[1]);
            }
        }

        return null;
    }
}

/// <summary>An event or organization page's visual identity, validated as a whole for both light and dark modes.</summary>
public sealed partial record EventPageDesign(
    EventPageLayout Layout,
    EventTypeface Typeface,
    EventTexture Texture,
    string? AccentColor,
    string? BackgroundColor,
    string? ForegroundColor,
    string? Tagline,
    string? HeroBannerUrl,
    EventSurfaceStyle SurfaceStyle = EventSurfaceStyle.Poster,
    EventCornerStyle CornerStyle = EventCornerStyle.Rounded,
    EventOrnamentStyle OrnamentStyle = EventOrnamentStyle.None,
    EventHeadlineStyle HeadlineStyle = EventHeadlineStyle.Uppercase,
    string? DarkAccentColor = null,
    string? DarkBackgroundColor = null,
    string? DarkForegroundColor = null)
{
    public const int MaxTaglineLength = 140;

    /// <summary>WCAG AA for normal text.</summary>
    public const double MinimumContrast = 4.5;

    public Result<EventPageDesign> Normalize()
    {
        if (!Enum.IsDefined(Layout) ||
            !Enum.IsDefined(Typeface) ||
            !Enum.IsDefined(Texture) ||
            !Enum.IsDefined(SurfaceStyle) ||
            !Enum.IsDefined(CornerStyle) ||
            !Enum.IsDefined(OrnamentStyle) ||
            !Enum.IsDefined(HeadlineStyle))
        {
            return Result.Failure<EventPageDesign>(PageDesignErrors.InvalidDesign);
        }

        string? accent = NormalizeColor(AccentColor);
        string? background = NormalizeColor(BackgroundColor);
        string? foreground = NormalizeColor(ForegroundColor);
        string? darkAccent = NormalizeColor(DarkAccentColor);
        string? darkBackground = NormalizeColor(DarkBackgroundColor);
        string? darkForeground = NormalizeColor(DarkForegroundColor);

        if ((AccentColor is { Length: > 0 } && accent is null) ||
            (BackgroundColor is { Length: > 0 } && background is null) ||
            (ForegroundColor is { Length: > 0 } && foreground is null) ||
            (DarkAccentColor is { Length: > 0 } && darkAccent is null) ||
            (DarkBackgroundColor is { Length: > 0 } && darkBackground is null) ||
            (DarkForegroundColor is { Length: > 0 } && darkForeground is null))
        {
            return Result.Failure<EventPageDesign>(PageDesignErrors.InvalidAccentColor);
        }

        if ((background is null) != (foreground is null) ||
            (darkBackground is null) != (darkForeground is null))
        {
            return Result.Failure<EventPageDesign>(PageDesignErrors.IncompletePalette);
        }

        if (background is not null)
        {
            double lightContrast = ContrastRatio(background, foreground!);
            if (lightContrast < MinimumContrast)
            {
                return Result.Failure<EventPageDesign>(PageDesignErrors.UnreadablePalette(lightContrast));
            }
        }

        if (darkBackground is not null)
        {
            double darkContrast = ContrastRatio(darkBackground, darkForeground!);
            if (darkContrast < MinimumContrast)
            {
                return Result.Failure<EventPageDesign>(PageDesignErrors.UnreadablePalette(darkContrast));
            }
        }

        string? tagline = string.IsNullOrWhiteSpace(Tagline) ? null : Tagline.Trim();
        if (tagline is { Length: > MaxTaglineLength } || (tagline is not null && tagline.Any(char.IsControl)))
        {
            return Result.Failure<EventPageDesign>(PageDesignErrors.TaglineTooLong(MaxTaglineLength));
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
            DarkAccentColor = darkAccent,
            DarkBackgroundColor = darkBackground,
            DarkForegroundColor = darkForeground,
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
