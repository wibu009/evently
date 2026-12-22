using Evently.Common.Domain;
using Evently.Common.Domain.Design;

#pragma warning disable CA1054, CA1056 // Image and link URLs are stored as validated strings (parsed by EventMedia).

namespace Evently.Modules.Events.Domain.Events;

/// <summary>What a section of the event page holds. <see cref="About"/> and <see cref="Venue"/> only mark the
/// position of the built-in sections: their content comes from the event itself.</summary>
public enum EventBlockKind
{
    About = 0,
    Venue = 1,
    Lineup = 2,
    Schedule = 3,
    Speakers = 4,
    Sponsors = 5,
    Faq = 6,
    EntryRules = 7,
    Highlights = 8,
    Numbers = 9,
    Quotes = 10,
    Text = 11,
    Countdown = 12
}

/// <summary>How the items of a block are laid out. <see cref="Auto"/> picks what suits the kind.</summary>
public enum EventBlockStyle
{
    Auto = 0,
    Cards = 1,
    List = 2,
    Showcase = 3
}

/// <summary>The band a block sits on, derived from the page palette so it stays readable.</summary>
public enum EventBlockTone
{
    Plain = 0,
    Tinted = 1,
    Accent = 2,
    Inverted = 3
}

/// <summary>One entry of a block: an artist, a session, a speaker, a sponsor, a question, a rule…</summary>
public sealed class EventContentItem
{
    public const int MaxTitleLength = 160;
    public const int MaxSubtitleLength = 120;
    public const int MaxLabelLength = 60;
    public const int MaxDetailLength = 1000;

    private EventContentItem()
    {
    }

    public EventContentItem(string title, string? subtitle, string? label, string? detail, string? imageUrl, string? linkUrl)
    {
        Title = title;
        Subtitle = subtitle;
        Label = label;
        Detail = detail;
        ImageUrl = imageUrl;
        LinkUrl = linkUrl;
    }

    /// <summary>The name, question, rule or figure.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Role, genre, room or the person behind a quote.</summary>
    public string? Subtitle { get; private set; }

    /// <summary>A short tag: a time, a stage, a sponsorship level.</summary>
    public string? Label { get; private set; }

    public string? Detail { get; private set; }

    public string? ImageUrl { get; private set; }

    public string? LinkUrl { get; private set; }

    internal Result<EventContentItem> Normalize()
    {
        string title = (Title ?? string.Empty).Trim();
        string? subtitle = EventContentText.Clean(Subtitle);
        string? label = EventContentText.Clean(Label);
        string? detail = EventContentText.Clean(Detail);

        if (title.Length is 0 or > MaxTitleLength ||
            subtitle is { Length: > MaxSubtitleLength } ||
            label is { Length: > MaxLabelLength } ||
            detail is { Length: > MaxDetailLength } ||
            EventContentText.HasControlCharacters(title, allowLineBreaks: false) ||
            EventContentText.HasControlCharacters(subtitle, allowLineBreaks: false) ||
            EventContentText.HasControlCharacters(label, allowLineBreaks: false) ||
            EventContentText.HasControlCharacters(detail, allowLineBreaks: true))
        {
            return Result.Failure<EventContentItem>(EventContentErrors.InvalidItem);
        }

        string? imageUrl = null;
        if (!string.IsNullOrWhiteSpace(ImageUrl))
        {
            Result<MediaSource> image = EventMedia.Parse(ImageUrl, EventMediaKind.Image);
            if (image.IsFailure)
            {
                return Result.Failure<EventContentItem>(image.Error);
            }

            imageUrl = image.Value.Url;
        }

        string? linkUrl = null;
        if (!string.IsNullOrWhiteSpace(LinkUrl))
        {
            Result<string> link = EventMedia.ParseHttpUrl(LinkUrl);
            if (link.IsFailure || !link.Value.StartsWith("https://", StringComparison.Ordinal))
            {
                return Result.Failure<EventContentItem>(EventContentErrors.InvalidLink);
            }

            linkUrl = link.Value;
        }

        return new EventContentItem(title, subtitle, label, detail, imageUrl, linkUrl);
    }
}

/// <summary>A section of the event page. The order of the blocks on the event is the order on the page.</summary>
public sealed class EventContentBlock
{
    public const int MaxHeadingLength = 80;
    public const int MaxBodyLength = 4000;
    public const int MaxItems = 40;

    private readonly List<EventContentItem> _items = [];

    private EventContentBlock()
    {
    }

    public EventContentBlock(
        EventBlockKind kind,
        EventBlockStyle style,
        EventBlockTone tone,
        bool isVisible,
        string? heading,
        string? body,
        IEnumerable<EventContentItem> items)
    {
        Kind = kind;
        Style = style;
        Tone = tone;
        IsVisible = isVisible;
        Heading = heading;
        Body = body;
        _items.AddRange(items);
    }

    public EventBlockKind Kind { get; private set; }

    public EventBlockStyle Style { get; private set; }

    public EventBlockTone Tone { get; private set; }

    /// <summary>A hidden block keeps its content for the organizer and never reaches the public page.</summary>
    public bool IsVisible { get; private set; }

    /// <summary>Replaces the default heading of the kind.</summary>
    public string? Heading { get; private set; }

    /// <summary>The text of a <see cref="EventBlockKind.Text"/> block, an introduction for the others.</summary>
    public string? Body { get; private set; }

    public IReadOnlyCollection<EventContentItem> Items => [.. _items];

    /// <summary>The page has one description, one place and one start time.</summary>
    internal bool IsUnique => Kind is EventBlockKind.About or EventBlockKind.Venue or EventBlockKind.Countdown;

    private bool HoldsItems => !IsUnique && Kind != EventBlockKind.Text;

    internal Result<EventContentBlock> Normalize()
    {
        if (!Enum.IsDefined(Kind) || !Enum.IsDefined(Style) || !Enum.IsDefined(Tone))
        {
            return Result.Failure<EventContentBlock>(EventContentErrors.InvalidBlock);
        }

        // Buyers always see what the event is and where it takes place.
        if (!IsVisible && (Kind is EventBlockKind.About or EventBlockKind.Venue))
        {
            return Result.Failure<EventContentBlock>(EventContentErrors.RequiredBlockHidden);
        }

        string? heading = EventContentText.Clean(Heading);
        string? body = EventContentText.Clean(Body);

        if (heading is { Length: > MaxHeadingLength } ||
            body is { Length: > MaxBodyLength } ||
            EventContentText.HasControlCharacters(heading, allowLineBreaks: false) ||
            EventContentText.HasControlCharacters(body, allowLineBreaks: true) ||
            _items.Count > MaxItems ||
            (!HoldsItems && _items.Count > 0))
        {
            return Result.Failure<EventContentBlock>(EventContentErrors.InvalidBlock);
        }

        List<EventContentItem> items = [];
        foreach (EventContentItem item in _items)
        {
            Result<EventContentItem> normalized = item.Normalize();
            if (normalized.IsFailure)
            {
                return Result.Failure<EventContentBlock>(normalized.Error);
            }

            items.Add(normalized.Value);
        }

        return new EventContentBlock(Kind, Style, Tone, IsVisible, heading, body, items);
    }
}

public static class EventContentErrors
{
    public static readonly Error InvalidBlock = Error.Problem(
        "Events.InvalidContentBlock",
        "A page section has an unknown type or style, too many entries, or text that is too long");

    public static readonly Error InvalidItem = Error.Problem(
        "Events.InvalidContentItem",
        "Every entry of a page section needs a title, and its texts must stay within their limits");

    public static readonly Error InvalidLink = Error.Problem(
        "Events.InvalidContentLink",
        "Links on a page section must be absolute https URLs");

    public static readonly Error RequiredBlockHidden = Error.Problem(
        "Events.RequiredBlockHidden",
        "The description and the venue can be moved but not hidden");

    public static readonly Error DuplicateBlock = Error.Problem(
        "Events.DuplicateContentBlock",
        "The description, the venue and the countdown can each appear only once");

    public static readonly Error Prohibited = Error.Problem(
        "Events.ProhibitedContent",
        "This change cannot be saved: the page contains text or links that are not allowed on Evently");

    public static Error TooManyBlocks(int max) => Error.Problem(
        "Events.TooManyContentBlocks",
        $"An event page can have at most {max} sections");
}

internal static class EventContentText
{
    public static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ReplaceLineEndings("\n");

    public static bool HasControlCharacters(string? value, bool allowLineBreaks) =>
        value is not null && value.Any(c => char.IsControl(c) && !(allowLineBreaks && c == '\n'));
}
