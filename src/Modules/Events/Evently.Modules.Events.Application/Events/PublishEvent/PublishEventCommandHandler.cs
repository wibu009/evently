using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;

namespace Evently.Modules.Events.Application.Events.PublishEvent;

internal sealed class PublishEventCommandHandler(
    IEventRepository eventRepository,
    ITicketTypeRepository ticketTypeRepository,
    IEventRevisionRepository revisionRepository,
    IEventRevisionRecorder revisionRecorder,
    IOrganizationSalesSnapshotReader salesSnapshotReader,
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

        if (!await ticketTypeRepository.ExistsAsync(@event.Id, cancellationToken))
        {
            return Result.Failure(EventErrors.NoTicketsFound);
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
}
