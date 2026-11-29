using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Events;

public static class EventErrors
{
    public static readonly Error AttestationRequired = Error.Problem(
        "Events.AttestationRequired",
        "Accept the publishing declaration (current version and text) before publishing.");

    public static Error NotFound(Guid eventId)
        => Error.NotFound("Events.NotFound", $"Event with id {eventId} not found");
    
    public static readonly Error StartDateInPast = Error.Problem("Events.StartDateInPast", "The event start date is in the past");
    
    public static readonly Error EndDatePrecedesStartDate = Error.Problem("Events.EndDatePrecedesStartDate", "The event end date precedes the start date");
    
    public static readonly Error NoTicketsFound = Error.Problem("Events.NoTicketsFound", "The event does not have any ticket types defined");
    
    public static readonly Error NotDraft = Error.Problem("Events.NotDraft", "The event is not in draft status");
    
    public static readonly Error AlreadyCanceled = Error.Problem("Events.AlreadyCanceled", "The event was already canceled");
    
    public static readonly Error AlreadyStarted = Error.Problem("Events.AlreadyStarted", "The event has already started");

    public static readonly Error NotPublished = Error.Problem("Events.NotPublished", "The event is not in published status");

    public static readonly Error NotStarted = Error.Problem("Events.NotStarted", "The event has not started yet");

    public static readonly Error CannotReschedule = Error.Problem("Events.CannotReschedule", "Canceled or completed events cannot be rescheduled");

    public static readonly Error CannotUpdate = Error.Problem("Events.CannotUpdate", "Canceled events cannot be updated");

    public static Error ImageNotFound(Guid imageId)
        => Error.NotFound("Events.ImageNotFound", $"Event image with id {imageId} not found");

    public static readonly Error InvalidImageUrl = Error.Problem("Events.InvalidImageUrl", "The image URL must be a non-empty value of at most 500 characters");

    public static readonly Error InvalidAccentColor = Error.Problem("Events.InvalidAccentColor", "The accent color must be a hex color like #7C3AED");

    public static readonly Error InvalidMediaUrl = Error.Problem(
        "Events.InvalidMediaUrl",
        "Media must be an absolute http(s) URL (images, .mp4/.webm videos, YouTube or Vimeo links) of at most 500 characters");

    public static readonly Error IncompletePalette = Error.Problem(
        "Events.IncompletePalette",
        "A custom palette needs both a background and a text color");

    public static Error UnreadablePalette(double ratio) => Error.Problem(
        "Events.UnreadablePalette",
        $"Text on this background would be hard to read (contrast {ratio:0.0}:1, needs at least {EventPageDesign.MinimumContrast}:1)");

    public static Error TaglineTooLong(int max) => Error.Problem("Events.TaglineTooLong", $"The tagline can be at most {max} characters");

    public static Error CaptionTooLong(int max) => Error.Problem("Events.CaptionTooLong", $"A caption can be at most {max} characters");

    public static readonly Error InvalidCoordinates = Error.Problem("Events.InvalidCoordinates", "Latitude and longitude must be given together and be valid coordinates");

    public static readonly Error VenueNameTooLong = Error.Problem("Events.VenueNameTooLong", "The venue name can be at most 120 characters");

    public static Error ImageLimitReached(int maxImages)
        => Error.Problem("Events.ImageLimitReached", $"An event can have at most {maxImages} media items");

    public static readonly Error UnderLegalHold = Error.Conflict(
        "Events.UnderLegalHold",
        "This event is under legal hold following a policy takedown and can no longer be modified");

    public static Error TakenDown(string? notice) => Error.Problem(
        "Events.TakenDown",
        string.IsNullOrWhiteSpace(notice)
            ? "This event has been removed for policy or legal compliance reasons."
            : notice);

    public static readonly Error AttestationInvalid = Error.Conflict(
        "Events.AttestationInvalid",
        "The publish compliance attestation is outdated or does not match the server clauses");

    public static Error ProhibitedContent(string reason) => Error.Problem(
        "Events.ProhibitedContent",
        $"This event cannot be published: {reason}");

    public static readonly Error InvalidTakedown = Error.Problem(
        "Events.InvalidTakedown",
        "Provide both a reason code and a public takedown notice");
}
