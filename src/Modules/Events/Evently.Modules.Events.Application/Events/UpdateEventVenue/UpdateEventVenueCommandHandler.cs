using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Domain.Events;

namespace Evently.Modules.Events.Application.Events.UpdateEventVenue;

internal sealed class UpdateEventVenueCommandHandler(
    IEventRepository eventRepository,
    IEventRevisionRecorder revisionRecorder,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateEventVenueCommand>
{
    public async Task<Result> Handle(UpdateEventVenueCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetWithImagesAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        Result result = @event.UpdateVenue(request.VenueName, request.Latitude, request.Longitude, request.VenueMapUrl);
        if (result.IsFailure)
        {
            return result;
        }

        if (@event.Status == EventStatus.Published)
        {
            await revisionRecorder.RecordAsync(@event, "UpdatedVenue", request.ActorId, cancellationToken: cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
