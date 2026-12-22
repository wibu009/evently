using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Domain.Events;

namespace Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;

internal sealed class UpdateEventContentBlocksCommandHandler(
    IEventRepository eventRepository,
    IEventRevisionRecorder revisionRecorder,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateEventContentBlocksCommand>
{
    public async Task<Result> Handle(UpdateEventContentBlocksCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetWithImagesAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        Result result = @event.UpdateContentBlocks(
        [
            .. request.Blocks.Select(block => new EventContentBlock(
                block.Kind,
                block.Style,
                block.Tone,
                block.IsVisible,
                block.Heading,
                block.Body,
                block.Items.Select(item => new EventContentItem(
                    item.Title,
                    item.Subtitle,
                    item.Label,
                    item.Detail,
                    item.ImageUrl,
                    item.LinkUrl))))
        ]);
        if (result.IsFailure)
        {
            return result;
        }

        if (@event.Status == EventStatus.Published)
        {
            // Publishing screened the page as it was then: free text added to a live page is screened again.
            // The price rule does not depend on the page, so it stays with publishing.
            EventScreeningOutcome screening = EventContentScreener.Screen(@event, isOrganizationVerified: true, maxTicketPrice: 0);
            if (screening.Severity == ScreeningSeverity.Blocked)
            {
                return Result.Failure(EventContentErrors.Prohibited);
            }

            if (screening.Severity == ScreeningSeverity.Flagged && !string.IsNullOrWhiteSpace(screening.Reason))
            {
                @event.Flag(screening.Reason);
            }

            await revisionRecorder.RecordAsync(@event, "UpdatedContent", request.ActorId, cancellationToken: cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
