using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Tickets;

namespace Evently.Modules.Ticketing.Application.Events.TakeDownEvent;

public sealed record TakeDownEventCommand(Guid EventId, string? PublicNotice) : ICommand;

internal sealed class TakeDownEventCommandHandler(
    IEventRepository eventRepository,
    ITicketTransferRepository transferRepository,
    EventOrderCloser orderCloser,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<TakeDownEventCommand>
{
    public async Task<Result> Handle(TakeDownEventCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        _ = @event.TakeDown(request.PublicNotice);
        DateTime utcNow = dateTimeProvider.UtcNow;
        IReadOnlyList<TicketTransfer> pendingTransfers = await transferRepository.GetPendingForEventAsync(@event.Id, cancellationToken);
        foreach (TicketTransfer transfer in pendingTransfers)
        {
            transfer.Cancel(utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Buyers are told by the refund itself (OrderRefundNotices), so a repeated takedown never leaves one of them out.
        return await orderCloser.CloseAllAsync(@event, cancellationToken);
    }
}
