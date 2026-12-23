using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Application.Abstractions.Payments;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;

namespace Evently.Modules.Events.Application.Events.PublishEvent;

internal sealed class PublishEventCommandHandler(
    IEventRepository eventRepository,
    ITicketTypeRepository ticketTypeRepository,
    IEventRevisionRepository revisionRepository,
    IEventRevisionRecorder revisionRecorder,
    IOrganizationSalesSnapshotReader salesSnapshotReader,
    PaidTicketGate paidTicketGate,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<PublishEventCommand>
{
    public async Task<Result> Handle(PublishEventCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetWithImagesAsync(request.EventId, cancellationToken);

        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        IReadOnlyList<TicketType> tiers = await ticketTypeRepository.GetForEventAsync(@event.Id, cancellationToken);
        if (tiers.Count == 0)
        {
            return Result.Failure(EventErrors.NoTicketsFound);
        }

        Result sellable = await CheckPricesAsync(@event, tiers, cancellationToken);
        if (sellable.IsFailure)
        {
            return sellable;
        }

        OrganizationSalesSnapshot? snapshot = await salesSnapshotReader.ForEventAsync(@event.Id, cancellationToken);
        Result withinLimits = snapshot is null
            ? Result.Failure(EventErrors.NotFound(request.EventId))
            : OrganizationSalesLimits.Check(snapshot, publishing: true);
        if (withinLimits.IsFailure)
        {
            return withinLimits;
        }

        DateTime utcNow = dateTimeProvider.UtcNow;

        // The clickwrap is the organizer's own statement that the listing is lawful: no attestation, no publishing.
        if (request.Attestation is not { } input)
        {
            return Result.Failure(EventErrors.AttestationRequired);
        }

        Result<EventPublishAttestation> attestation = EventPublishAttestation.Create(
            @event.Id,
            @event.OrganizationId,
            request.ActorId,
            input.Version,
            input.TextSha256,
            input.PermitReference,
            input.ClientIp ?? request.ClientIp,
            input.UserAgent,
            utcNow);

        if (attestation.IsFailure)
        {
            return attestation;
        }

        revisionRepository.InsertAttestation(attestation.Value);

        EventScreeningOutcome screening = EventContentScreener.Screen(
            @event,
            snapshot!.Status == OrganizationStatus.Verified,
            snapshot.MaxTicketPrice);

        if (screening.Severity == ScreeningSeverity.Blocked)
        {
            return Result.Failure(EventErrors.ProhibitedContent(screening.Reason ?? "Listing violates platform safety rules."));
        }

        if (screening.Severity == ScreeningSeverity.Flagged && !string.IsNullOrWhiteSpace(screening.Reason))
        {
            @event.Flag(screening.Reason);
        }

        Result result = @event.Publish(utcNow);
        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        await revisionRecorder.RecordAsync(
            @event,
            "Published",
            request.ActorId,
            request.Attestation?.ClientIp ?? request.ClientIp,
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    /// <summary>
    /// Every price must be one the event's currency can charge (a draft may have changed currency since the price was
    /// typed), and buyers must have a way to pay in it.
    /// </summary>
    private async Task<Result> CheckPricesAsync(Event @event, IReadOnlyList<TicketType> tiers, CancellationToken cancellationToken)
    {
        foreach (TicketType tier in tiers)
        {
            Result price = Currencies.AreSame(tier.Currency, @event.Currency)
                ? TicketPrice.Check(tier.Price, @event.Currency)
                : Result.Failure(TicketTypeErrors.CurrencyMismatch(@event.Currency));
            if (price.IsFailure)
            {
                return Result.Failure(TicketTypeErrors.InTier(tier.Name, price.Error));
            }
        }

        if (tiers.All(t => t.Price == decimal.Zero))
        {
            return Result.Success();
        }

        return await paidTicketGate.CheckAsync(@event, cancellationToken);
    }
}
