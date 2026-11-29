using System.Text.RegularExpressions;
using Evently.Common.Domain;

#pragma warning disable CA1054 // Organizer-supplied URLs arrive as strings and are parsed/normalised here.

namespace Evently.Modules.Events.Domain.Events;

public enum EventMediaKind
{
    Image = 0,
    Video = 1,
    YouTube = 2,
    Vimeo = 3
}

/// <summary>A validated, normalised media reference.</summary>
/// <param name="Kind">What the URL points at.</param>
/// <param name="Url">The canonical URL to store.</param>
/// <param name="ExternalId">Provider video id for YouTube / Vimeo; null otherwise.</param>
public sealed record MediaSource(EventMediaKind Kind, string Url, string? ExternalId);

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
        if (string.IsNullOrWhiteSpace(url) || url.Trim().Length > MaxUrlLength ||
            !Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            return Result.Failure<MediaSource>(EventErrors.InvalidMediaUrl);
        }

        string host = uri.Host.ToLowerInvariant();

        string? youTube = YouTubeIdFrom(uri, host);
        if (youTube is not null)
        {
            return new MediaSource(EventMediaKind.YouTube, $"https://www.youtube.com/watch?v={youTube}", youTube);
        }

        string? vimeo = VimeoIdFrom(uri, host);
        if (vimeo is not null)
        {
            return new MediaSource(EventMediaKind.Vimeo, $"https://vimeo.com/{vimeo}", vimeo);
        }

        if (requestedKind is EventMediaKind.YouTube or EventMediaKind.Vimeo)
        {
            return Result.Failure<MediaSource>(EventErrors.InvalidMediaUrl);
        }

        bool looksLikeVideo = VideoExtensions.Any(ext => uri.AbsolutePath.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
        EventMediaKind kind = requestedKind ?? (looksLikeVideo ? EventMediaKind.Video : EventMediaKind.Image);

        return new MediaSource(kind, uri.AbsoluteUri, null);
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
