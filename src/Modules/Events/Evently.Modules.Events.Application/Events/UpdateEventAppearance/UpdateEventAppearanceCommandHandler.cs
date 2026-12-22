using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Domain.Events;

namespace Evently.Modules.Events.Application.Events.UpdateEventAppearance;

internal sealed class UpdateEventAppearanceCommandHandler(
    IEventRepository eventRepository,
    IEventRevisionRecorder revisionRecorder,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateEventAppearanceCommand>
{
    public async Task<Result> Handle(UpdateEventAppearanceCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetWithImagesAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        Result result = @event.UpdateAppearance(new EventPageDesign(
            request.Layout,
            request.Typeface,
            request.Texture,
            request.AccentColor,
            request.BackgroundColor,
            request.ForegroundColor,
            request.Tagline,
            request.HeroBannerUrl,
            request.SurfaceStyle,
            request.CornerStyle,
            request.OrnamentStyle,
            request.HeadlineStyle,
            request.DarkAccentColor,
            request.DarkBackgroundColor,
            request.DarkForegroundColor));
        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        if (@event.Status == EventStatus.Published)
        {
            await revisionRecorder.RecordAsync(@event, "UpdatedAppearance", request.ActorId, cancellationToken: cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
