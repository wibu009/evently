using Evently.Common.Domain;
using Evently.Common.Domain.Design;

namespace Evently.Modules.Events.Domain.Events;

/// <summary>
/// A gallery image attached to an event. Images are display-only metadata:
/// adding, removing or promoting them never raises domain events, so the
/// catalog stays fast and no integration events fan out to other modules.
/// </summary>
public sealed class EventImage : Entity
{
    private EventImage()
    {
    }

    public Guid Id { get; private init; }
    public Guid EventId { get; private init; }
    /// <summary>Image or video URL (canonical watch URL for YouTube / Vimeo).</summary>
    public string ImageUrl { get; private set; }

    public EventMediaKind Kind { get; private set; }

    /// <summary>YouTube / Vimeo video id; the page builds the embed URL from it.</summary>
    public string? ExternalId { get; private set; }

    public string? Caption { get; private set; }
    public bool IsCover { get; private set; }
    public int DisplayOrder { get; private set; }
    public DateTime CreatedAtUtc { get; private init; }

    internal static Result<EventImage> Create(Event @event, MediaSource source, string? caption, bool isCover, int displayOrder, DateTime utcNow)
    {
        string? normalizedCaption = string.IsNullOrWhiteSpace(caption) ? null : caption.Trim();
        if (normalizedCaption is { Length: > EventMedia.MaxCaptionLength })
        {
            return Result.Failure<EventImage>(EventErrors.CaptionTooLong(EventMedia.MaxCaptionLength));
        }

        return new EventImage
        {
            Id = Guid.CreateVersion7(),
            EventId = @event.Id,
            ImageUrl = source.Url,
            Kind = source.Kind,
            ExternalId = source.ExternalId,
            Caption = normalizedCaption,
            IsCover = isCover,
            DisplayOrder = displayOrder,
            CreatedAtUtc = utcNow
        };
    }

    internal void PromoteToCover()
    {
        IsCover = true;
    }

    internal void DemoteFromCover()
    {
        IsCover = false;
    }
}
