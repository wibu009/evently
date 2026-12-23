using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Money;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.TicketTypes;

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

    /// <summary>
    /// ISO code every tier of the event is priced and paid in. Fixed once the event is on sale. The database keeps the
    /// tiers in step with it (a tier can't be stored in another currency).
    /// </summary>
    public string Currency { get; private set; }

    /// <summary>What buyers were promised about refunds. Once on sale it can only become more generous.</summary>
    public RefundPolicy RefundPolicy { get; private set; }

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

    public EventSurfaceStyle SurfaceStyle { get; private set; }

    public EventCornerStyle CornerStyle { get; private set; }

    public EventOrnamentStyle OrnamentStyle { get; private set; }

    public EventHeadlineStyle HeadlineStyle { get; private set; }

    /// <summary>Custom page background (hex). Set together with <see cref="ForegroundColor"/>, contrast-checked.</summary>
    public string? BackgroundColor { get; private set; }

    public string? ForegroundColor { get; private set; }

    public string? DarkAccentColor { get; private set; }

    public string? DarkBackgroundColor { get; private set; }

    public string? DarkForegroundColor { get; private set; }

    /// <summary>A one-line hook shown under the title.</summary>
    public string? Tagline { get; private set; }

    public bool LegalHold { get; private set; }

    public DateTime? TakenDownAtUtc { get; private set; }

    public Guid? TakenDownBy { get; private set; }

    public string? TakedownReasonCode { get; private set; }

    public string? TakedownPublicNotice { get; private set; }

    public string? TakedownLegalBasisRef { get; private set; }

    public bool FlaggedForReview { get; private set; }

    public string? FlagReason { get; private set; }

    private readonly List<EventImage> _images = [];
    public IReadOnlyCollection<EventImage> Images => [.. _images];

    private readonly List<EventContentBlock> _contentBlocks = [];

    /// <summary>The sections of the event page, in page order.</summary>
    public IReadOnlyCollection<EventContentBlock> ContentBlocks => [.. _contentBlocks];

    public static Result<Event> Create(
        Category category,
        Guid organizationId,
        string title,
        string description,
        string location,
        DateTime startAtUtc,
        DateTime? endAtUtc,
        string currency)
    {
        if (endAtUtc.HasValue && endAtUtc < startAtUtc)
        {
            return Result.Failure<Event>(EventErrors.EndDatePrecedesStartDate);
        }

        if (!Currencies.IsSupported(currency))
        {
            return Result.Failure<Event>(TicketTypeErrors.UnsupportedCurrency(currency));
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
            Currency = Currencies.Normalize(currency),
            RefundPolicy = RefundPolicies.Default,
            Status = EventStatus.Draft
        };

        @event.RaiseDomainEvent(new EventCreatedDomainEvent(@event.Id));

        return @event;
    }

    public Result Publish(DateTime utcNow)
    {
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

        if (Status != EventStatus.Draft)
        {
            return Result.Failure(EventErrors.NotDraft);
        }
        
        Status = EventStatus.Published;
        PublishedAtUtc = utcNow;
        
        RaiseDomainEvent(new EventPublishedDomainEvent(Id, FlaggedForReview));
        
        return Result.Success();
    }
    
    /// <summary>
    /// Sells the event in another currency. Only a draft can change: buyers of a published event have seen, and maybe
    /// paid, its prices.
    /// </summary>
    public Result ChangeCurrency(string currency)
    {
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

        if (Status != EventStatus.Draft)
        {
            return Result.Failure(EventErrors.CurrencyLocked);
        }

        if (!Currencies.IsSupported(currency))
        {
            return Result.Failure(TicketTypeErrors.UnsupportedCurrency(currency));
        }

        Currency = Currencies.Normalize(currency);

        return Result.Success();
    }

    /// <summary>Changes the refund promise. People who bought under it keep at least what they were promised.</summary>
    public Result ChangeRefundPolicy(RefundPolicy refundPolicy)
    {
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

        if (Status is EventStatus.Completed or EventStatus.Canceled)
        {
            return Result.Failure(EventErrors.CannotUpdate);
        }

        if (Status == EventStatus.Published && !refundPolicy.IsAtLeastAsGenerousAs(RefundPolicy))
        {
            return Result.Failure(EventErrors.RefundPolicyLocked);
        }

        if (RefundPolicy == refundPolicy)
        {
            return Result.Success();
        }

        RefundPolicy = refundPolicy;

        if (Status == EventStatus.Published)
        {
            RaiseDomainEvent(new EventRefundPolicyChangedDomainEvent(Id, refundPolicy));
        }

        return Result.Success();
    }

    public Result Reschedule(DateTime startAtUtc, DateTime? endAtUtc)
    {
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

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
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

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
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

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
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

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
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure<EventImage>(EventErrors.UnderLegalHold);
        }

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
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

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
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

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
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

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
        SurfaceStyle = normalized.Value.SurfaceStyle;
        CornerStyle = normalized.Value.CornerStyle;
        OrnamentStyle = normalized.Value.OrnamentStyle;
        HeadlineStyle = normalized.Value.HeadlineStyle;
        AccentColor = normalized.Value.AccentColor;
        BackgroundColor = normalized.Value.BackgroundColor;
        ForegroundColor = normalized.Value.ForegroundColor;
        DarkAccentColor = normalized.Value.DarkAccentColor;
        DarkBackgroundColor = normalized.Value.DarkBackgroundColor;
        DarkForegroundColor = normalized.Value.DarkForegroundColor;
        Tagline = normalized.Value.Tagline;
        HeroBannerUrl = normalized.Value.HeroBannerUrl;

        return Result.Success();
    }

    public const int MaxContentBlocks = 16;

    /// <summary>
    /// Replaces the sections of the event page. Display-only, like <see cref="UpdateAppearance"/>:
    /// nothing fans out to other modules.
    /// </summary>
    public Result UpdateContentBlocks(IReadOnlyCollection<EventContentBlock> blocks)
    {
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

        if (Status == EventStatus.Canceled)
        {
            return Result.Failure(EventErrors.CannotUpdate);
        }

        if (blocks.Count > MaxContentBlocks)
        {
            return Result.Failure(EventContentErrors.TooManyBlocks(MaxContentBlocks));
        }

        List<EventContentBlock> normalizedBlocks = [];
        foreach (EventContentBlock block in blocks)
        {
            Result<EventContentBlock> normalized = block.Normalize();
            if (normalized.IsFailure)
            {
                return normalized;
            }

            if (block.IsUnique && normalizedBlocks.Exists(b => b.Kind == block.Kind))
            {
                return Result.Failure(EventContentErrors.DuplicateBlock);
            }

            normalizedBlocks.Add(normalized.Value);
        }

        _contentBlocks.Clear();
        _contentBlocks.AddRange(normalizedBlocks);

        return Result.Success();
    }

    /// <summary>Where the event happens: shown on a map with directions on the event page.</summary>
    public Result UpdateVenue(string? venueName, double? latitude, double? longitude, string? venueMapUrl)
    {
        if (LegalHold || Status == EventStatus.TakenDown)
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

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

    /// <summary>
    /// Staff policy or legal takedown: hides the listing, places it under legal hold so evidence
    /// cannot be altered, and notifies downstream Ticketing to freeze sales and transfers.
    /// </summary>
    public Result Takedown(
        Guid moderatorId,
        string reasonCode,
        string publicNotice,
        string? legalBasisRef,
        DateTime utcNow,
        bool suspendOrganization = false,
        bool blacklistIdentities = false)
    {
        if (string.IsNullOrWhiteSpace(reasonCode) || string.IsNullOrWhiteSpace(publicNotice))
        {
            return Result.Failure(EventErrors.InvalidTakedown);
        }

        if (Status == EventStatus.TakenDown && LegalHold)
        {
            return Result.Success();
        }

        string cleanCode = reasonCode.Trim();
        string cleanNotice = publicNotice.Trim();
        string? cleanRef = string.IsNullOrWhiteSpace(legalBasisRef) ? null : legalBasisRef.Trim();

        Status = EventStatus.TakenDown;
        LegalHold = true;
        TakenDownAtUtc = utcNow;
        TakenDownBy = moderatorId;
        TakedownReasonCode = cleanCode.Length > 60 ? cleanCode[..60] : cleanCode;
        TakedownPublicNotice = cleanNotice.Length > 500 ? cleanNotice[..500] : cleanNotice;
        TakedownLegalBasisRef = cleanRef is { Length: > 120 } ? cleanRef[..120] : cleanRef;
        FlaggedForReview = false;
        FlagReason = null;

        RaiseDomainEvent(new EventTakenDownDomainEvent(
            Id,
            TakedownPublicNotice,
            suspendOrganization,
            blacklistIdentities,
            moderatorId,
            TakedownReasonCode));

        return Result.Success();
    }

    public void Flag(string reason)
    {
        FlaggedForReview = true;
        string clean = reason.Trim();
        FlagReason = clean.Length > 300 ? clean[..300] : clean;
    }

    public void ClearFlag()
    {
        bool wasHeld = FlaggedForReview && Status == EventStatus.Published;

        FlaggedForReview = false;
        FlagReason = null;

        if (wasHeld)
        {
            RaiseDomainEvent(new EventReviewClearedDomainEvent(Id));
        }
    }
}
