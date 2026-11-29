using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;

namespace Evently.Modules.Ticketing.Application.Events.ReleaseSales;

/// <summary>Opens sales of a listing that was held for review once Evently staff cleared it.</summary>
public sealed record ReleaseEventSalesCommand(Guid EventId) : ICommand;

internal sealed class ReleaseEventSalesCommandHandler(IEventRepository eventRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<ReleaseEventSalesCommand>
{
    public async Task<Result> Handle(ReleaseEventSalesCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        @event.ReleaseSalesAfterReview();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
