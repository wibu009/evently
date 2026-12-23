using Evently.Common.Domain.Organizations;
namespace Evently.Modules.Events.Domain.Events;

public enum ScreeningSeverity
{
    Clean = 0,
    Flagged = 1,
    Blocked = 2
}

public sealed record EventScreeningOutcome(ScreeningSeverity Severity, string? Reason)
{
    public static readonly EventScreeningOutcome Clean = new(ScreeningSeverity.Clean, null);
}

/// <summary>
/// Deterministic pre-publish automated screening for clearly prohibited schemes and phishing
/// links. Keeps Evently reactive and objective without human pre-editorial control.
/// </summary>
public static class EventContentScreener
{
    private static readonly string[] HardBlockedPhrases =
    [
        "guaranteed crypto return",
        "ponzi",
        "pyramid scheme",
        "unlicensed casino",
        "illegal narcotics",
        "firearms sale",
        "counterfeit currency"
    ];

    private static readonly string[] BlockedShortenerHosts =
    [
        "bit.ly",
        "tinyurl.com",
        "t.co",
        "goo.gl"
    ];

    private static readonly string[] FlaggedPhrases =
    [
        "forex signal",
        "binary options",
        "crypto airdrop",
        "vip investment",
        "adult private party"
    ];

    public static EventScreeningOutcome Screen(
        Event @event,
        bool isOrganizationVerified,
        decimal maxTicketPrice)
    {
        string corpus = string.Join(
            ' ',
            @event.Title,
            @event.Description,
            @event.Tagline ?? string.Empty,
            @event.Location,
            @event.VenueName ?? string.Empty,
            string.Join(' ', EnumerateBlockTexts(@event))).ToLowerInvariant();

        foreach (string phrase in HardBlockedPhrases)
        {
            if (corpus.Contains(phrase, StringComparison.Ordinal))
            {
                return new EventScreeningOutcome(
                    ScreeningSeverity.Blocked,
                    $"Listing contains prohibited phrase '{phrase}'.");
            }
        }

        foreach (string url in EnumerateUrls(@event))
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
                BlockedShortenerHosts.Contains(uri.Host.ToLowerInvariant(), StringComparer.Ordinal))
            {
                return new EventScreeningOutcome(
                    ScreeningSeverity.Blocked,
                    $"Shortened redirect URLs ('{uri.Host}') are not permitted on event pages.");
            }
        }

        foreach (string phrase in FlaggedPhrases)
        {
            if (corpus.Contains(phrase, StringComparison.Ordinal))
            {
                return new EventScreeningOutcome(
                    ScreeningSeverity.Flagged,
                    $"Listing matched high-risk keyword '{phrase}'.");
            }
        }

        if (!isOrganizationVerified && maxTicketPrice > UnverifiedOrganizationLimits.MaxPaidValuePerEvent(SalesLevel.Starter, @event.Currency))
        {
            return new EventScreeningOutcome(
                ScreeningSeverity.Flagged,
                "Unverified organization listing a high-value ticket tier.");
        }

        return EventScreeningOutcome.Clean;
    }

    private static IEnumerable<string> EnumerateUrls(Event @event)
    {
        if (!string.IsNullOrWhiteSpace(@event.VenueMapUrl))
        {
            yield return @event.VenueMapUrl;
        }

        if (!string.IsNullOrWhiteSpace(@event.HeroBannerUrl))
        {
            yield return @event.HeroBannerUrl;
        }

        foreach (EventImage image in @event.Images)
        {
            yield return image.ImageUrl;
        }

        foreach (EventContentItem item in @event.ContentBlocks.SelectMany(b => b.Items))
        {
            if (item.ImageUrl is not null)
            {
                yield return item.ImageUrl;
            }

            if (item.LinkUrl is not null)
            {
                yield return item.LinkUrl;
            }
        }
    }

    /// <summary>Hidden sections are screened too: showing them later must not bring in unscreened text.</summary>
    private static IEnumerable<string> EnumerateBlockTexts(Event @event)
    {
        foreach (EventContentBlock block in @event.ContentBlocks)
        {
            yield return block.Heading ?? string.Empty;
            yield return block.Body ?? string.Empty;

            foreach (EventContentItem item in block.Items)
            {
                yield return string.Join(' ', item.Title, item.Subtitle, item.Label, item.Detail);
            }
        }
    }
}
