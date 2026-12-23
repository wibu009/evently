using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;

namespace Evently.Modules.Ticketing.Application.Events.RefundPaymentsForEvent;

internal sealed class RefundPaymentsForEventCommandHandler(
    IEventRepository eventRepository,
    EventOrderCloser orderCloser,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RefundPaymentsForEventCommand>
{
    public async Task<Result> Handle(RefundPaymentsForEventCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        // The cancellation is only reported as finished when every buyer has their refund booked.
        Result closed = await orderCloser.CloseAllAsync(@event, cancellationToken);
        if (closed.IsFailure)
        {
            return closed;
        }

        @event.PaymentsRefunded();
        @event.TicketsArchived();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
