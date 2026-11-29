using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Categories;

#pragma warning disable CA1054 // Image/banner URLs are stored as validated strings by design (EF-mapped value, validated as absolute http(s) at the application boundary).

namespace Evently.Modules.Events.Domain.Events;

public sealed class Event : Entity
{
    private Event()
    {
    }
    
    public Guid Id { get; private init; }
    public Guid CategoryId { get; private set; }

    /// <summary>The organization that runs (and earns from) this event.</summary>
    public Guid OrganizationId { get; private init; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string Location { get; private set; }
    public DateTime StartAtUtc { get; private set; }
    public DateTime? EndAtUtc { get; private set; }
    public EventStatus Status { get; private set; }

    public DateTime? PublishedAtUtc { get; private set; }

    /// <summary>Name of the place, e.g. "Harbour Hall". <see cref="Location"/> holds the street address.</summary>
    public string? VenueName { get; private set; }

    public double? Latitude { get; private set; }

    public double? Longitude { get; private set; }

    /// <summary>The organizer's own venue / floor plan image (zones, stages, entrances).</summary>
    public string? VenueMapUrl { get; private set; }

    /// <summary>
    /// Optional hero banner shown on the event detail page. Falls back to the
    /// cover gallery image, then to the generated gradient, when not set.
    /// </summary>
    public string? HeroBannerUrl { get; private set; }

    /// <summary>
    /// Optional accent color (hex, e.g. #7C3AED) used to theme the event detail
    /// page and its tickets. Falls back to the brand color when not set.
    /// </summary>
    public string? AccentColor { get; private set; }

    public EventPageLayout Layout { get; private set; }

    public EventTypeface Typeface { get; private set; }

    public EventTexture Texture { get; private set; }

    /// <summary>Custom page background (hex). Set together with <see cref="ForegroundColor"/>, contrast-checked.</summary>
    public string? BackgroundColor { get; private set; }

    public string? ForegroundColor { get; private set; }

    /// <summary>A one-line hook shown under the title.</summary>
    public string? Tagline { get; private set; }

    private readonly List<EventImage> _images = [];
    public IReadOnlyCollection<EventImage> Images => [.. _images];

    public static Result<Event> Create(
        Category category,
        Guid organizationId,
        string title,
        string description,
        string location,
        DateTime startAtUtc,
        DateTime? endAtUtc)
    {
        if (endAtUtc.HasValue && endAtUtc < startAtUtc)
        {
            return Result.Failure<Event>(EventErrors.EndDatePrecedesStartDate);
        }

        var @event = new Event
        {
            Id = Guid.CreateVersion7(),
            CategoryId = category.Id,
            OrganizationId = organizationId,
            Title = title,
            Description = description,
            Location = location,
            StartAtUtc = startAtUtc,
            EndAtUtc = endAtUtc,
            Status = EventStatus.Draft
        };

        @event.RaiseDomainEvent(new EventCreatedDomainEvent(@event.Id));

        return @event;
    }

    public Result Publish(DateTime utcNow)
    {
        if (Status != EventStatus.Draft)
        {
            return Result.Failure(EventErrors.NotDraft);
        }
        
        Status = EventStatus.Published;
        PublishedAtUtc = utcNow;
        
        RaiseDomainEvent(new EventPublishedDomainEvent(Id));
        
        return Result.Success();
    }
    
    public Result Reschedule(DateTime startAtUtc, DateTime? endAtUtc)
    {
        if (Status is EventStatus.Completed or EventStatus.Canceled)
        {
            return Result.Failure(EventErrors.CannotReschedule);
        }

        if (StartAtUtc == startAtUtc && EndAtUtc == endAtUtc)
        {
            return Result.Success();
        }

        if (endAtUtc.HasValue && endAtUtc < startAtUtc)
        {
            return Result.Failure(EventErrors.EndDatePrecedesStartDate);
        }

        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;

        RaiseDomainEvent(new EventRescheduledDomainEvent(Id, startAtUtc, endAtUtc));

        return Result.Success();
    }

    public Result UpdateDetails(string title, string description, string location)
    {
        if (Status == EventStatus.Canceled)
        {
            return Result.Failure(EventErrors.CannotUpdate);
        }

        if (Title == title && Description == description && Location == location)
        {
            return Result.Success();
        }

        Title = title;
        Description = description;
        Location = location;

        RaiseDomainEvent(new EventUpdatedDomainEvent(Id));

        return Result.Success();
    }

    /// <summary>
    /// Completes a published event after it has taken place.
    /// Completed events disappear from the public search catalog.
    /// </summary>
    public Result Complete(DateTime utcNow)
    {
        if (Status != EventStatus.Published)
        {
            return Result.Failure(EventErrors.NotPublished);
        }

        if (StartAtUtc > utcNow)
        {
            return Result.Failure(EventErrors.NotStarted);
        }

        Status = EventStatus.Completed;

        RaiseDomainEvent(new EventCompletedDomainEvent(Id));

        return Result.Success();
    }

    public Result Cancel(DateTime utcNow)
    {
        if (Status == EventStatus.Canceled)
        {
            return Result.Failure(EventErrors.AlreadyCanceled);
        }

        if (StartAtUtc < utcNow)
        {
            return Result.Failure(EventErrors.AlreadyStarted);
        }
        
        Status = EventStatus.Canceled;
        
        RaiseDomainEvent(new EventCanceledDomainEvent(Id));
        
        return Result.Success();
    }

    /// <summary>
    /// The gallery is capped so a single event cannot bloat the catalog queries.
    /// </summary>
    public const int MaxImagesPerEvent = 8;

    public Result<EventImage> AddMedia(string url, EventMediaKind? kind, string? caption, DateTime utcNow)
    {
        if (Status == EventStatus.Canceled)
        {
            return Result.Failure<EventImage>(EventErrors.CannotUpdate);
        }

        if (_images.Count >= MaxImagesPerEvent)
        {
            return Result.Failure<EventImage>(EventErrors.ImageLimitReached(MaxImagesPerEvent));
        }

        Result<MediaSource> source = EventMedia.Parse(url, kind);
        if (source.IsFailure)
        {
            return Result.Failure<EventImage>(source.Error);
        }

        bool isCover = _images.Count == 0;

        Result<EventImage> result = EventImage.Create(this, source.Value, caption, isCover, _images.Count, utcNow);
        if (result.IsFailure)
        {
            return result;
        }

        _images.Add(result.Value);

        return result.Value;
    }

    public Result RemoveImage(Guid imageId)
    {
        EventImage? image = _images.Find(i => i.Id == imageId);
        if (image is null)
        {
            return Result.Failure(EventErrors.ImageNotFound(imageId));
        }

        _images.Remove(image);

        if (image.IsCover)
        {
            EventImage? next = _images.MinBy(i => i.DisplayOrder);
            next?.PromoteToCover();
        }

        return Result.Success();
    }

    public Result SetCoverImage(Guid imageId)
    {
        EventImage? image = _images.Find(i => i.Id == imageId);
        if (image is null)
        {
            return Result.Failure(EventErrors.ImageNotFound(imageId));
        }

        foreach (EventImage other in _images)
        {
            other.DemoteFromCover();
        }

        image.PromoteToCover();

        return Result.Success();
    }

    /// <summary>
    /// Sets the event page's visual identity (layout, type, palette, texture, tagline, hero).
    /// Display-only: no domain events are raised and nothing fans out to other modules.
    /// </summary>
    public Result UpdateAppearance(EventPageDesign design)
    {
        if (Status == EventStatus.Canceled)
        {
            return Result.Failure(EventErrors.CannotUpdate);
        }

        Result<EventPageDesign> normalized = design.Normalize();
        if (normalized.IsFailure)
        {
            return normalized;
        }

        Layout = normalized.Value.Layout;
        Typeface = normalized.Value.Typeface;
        Texture = normalized.Value.Texture;
        AccentColor = normalized.Value.AccentColor;
        BackgroundColor = normalized.Value.BackgroundColor;
        ForegroundColor = normalized.Value.ForegroundColor;
        Tagline = normalized.Value.Tagline;
        HeroBannerUrl = normalized.Value.HeroBannerUrl;

        return Result.Success();
    }

    /// <summary>Where the event happens: shown on a map with directions on the event page.</summary>
    public Result UpdateVenue(string? venueName, double? latitude, double? longitude, string? venueMapUrl)
    {
        if (Status == EventStatus.Canceled)
        {
            return Result.Failure(EventErrors.CannotUpdate);
        }

        if ((latitude is null) != (longitude is null) ||
            latitude is < -90 or > 90 ||
            longitude is < -180 or > 180)
        {
            return Result.Failure(EventErrors.InvalidCoordinates);
        }

        string? mapUrl = null;
        if (!string.IsNullOrWhiteSpace(venueMapUrl))
        {
            Result<MediaSource> map = EventMedia.Parse(venueMapUrl, EventMediaKind.Image);
            if (map.IsFailure)
            {
                return map;
            }

            mapUrl = map.Value.Url;
        }

        string? name = string.IsNullOrWhiteSpace(venueName) ? null : venueName.Trim();
        if (name is { Length: > 120 })
        {
            return Result.Failure(EventErrors.VenueNameTooLong);
        }

        VenueName = name;
        Latitude = latitude;
        Longitude = longitude;
        VenueMapUrl = mapUrl;

        return Result.Success();
    }
}
