using Evently.Common.Domain;
using Evently.Common.Domain.Design;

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

    public static readonly Error InvalidAccentColor = PageDesignErrors.InvalidAccentColor;

    public static readonly Error InvalidDesign = PageDesignErrors.InvalidDesign;

    public static readonly Error InvalidMediaUrl = PageDesignErrors.InvalidMediaUrl;

    public static readonly Error IncompletePalette = PageDesignErrors.IncompletePalette;

    public static Error UnreadablePalette(double ratio) => PageDesignErrors.UnreadablePalette(ratio);

    public static Error TaglineTooLong(int max) => PageDesignErrors.TaglineTooLong(max);

    public static Error CaptionTooLong(int max) => Error.Problem("Events.CaptionTooLong", $"A caption can be at most {max} characters");

    public static readonly Error InvalidCoordinates = Error.Problem("Events.InvalidCoordinates", "Latitude and longitude must be given together and be valid coordinates");

    public static readonly Error CurrencyLocked = Error.Conflict(
        "Events.CurrencyLocked",
        "The currency can only be changed while the event is a draft");

    public static readonly Error PaymentGatewayRequired = Error.Problem(
        "Events.PaymentGatewayRequired",
        "Connect a payment gateway before publishing paid tickets (Studio → Payments)");

    public static Error PaymentGatewayCurrency(string currency) => Error.Problem(
        "Events.PaymentGatewayCurrency",
        $"None of your payment gateways accepts {currency}. Connect one that does, or change the currency of the event.");

    public static readonly Error RefundPolicyLocked = Error.Conflict(
        "Events.RefundPolicyLocked",
        "Tickets are already on sale under this refund policy, so it can only become more generous");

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
