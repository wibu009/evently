using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Application.Abstractions.Payments;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;

namespace Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypePrice;

internal sealed class UpdateTicketTypePriceCommandHandler(
    ITicketTypeRepository ticketTypeRepository,
    IEventRepository eventRepository,
    IOrganizationSalesSnapshotReader salesSnapshotReader,
    PaidTicketGate paidTicketGate,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateTicketTypePriceCommand>
{
    public async Task<Result> Handle(UpdateTicketTypePriceCommand request, CancellationToken cancellationToken)
    {
        TicketType? ticketType = await ticketTypeRepository.GetAsync(request.TicketTypeId, cancellationToken);

        if (ticketType is null)
        {
            return Result.Failure(TicketTypeErrors.NotFound(request.TicketTypeId));
        }

        Event? @event = await eventRepository.GetAsync(ticketType.EventId, cancellationToken);
        if (@event is { LegalHold: true } or { Status: EventStatus.TakenDown })
        {
            return Result.Failure(EventErrors.UnderLegalHold);
        }

        if (@event is { Status: EventStatus.Published } && request.Price > decimal.Zero && ticketType.Price == decimal.Zero)
        {
            Result payable = await paidTicketGate.CheckAsync(@event, cancellationToken);
            if (payable.IsFailure)
            {
                return payable;
            }
        }

        // Raising a price raises the value on sale: it counts against the plan like a new tier.
        decimal oldValue = ticketType.Price > 0 ? ticketType.Price * ticketType.Quantity : 0;
        decimal newValue = request.Price > 0 ? request.Price * ticketType.Quantity : 0;
        if (newValue > oldValue && await salesSnapshotReader.ForEventAsync(ticketType.EventId, cancellationToken) is { } snapshot)
        {
            Result withinLimits = OrganizationSalesLimits.Check(snapshot, publishing: false, newValue - oldValue, ticketType.Currency);
            if (withinLimits.IsFailure)
            {
                return withinLimits;
            }
        }

        Result updated = ticketType.UpdatePrice(request.Price);
        if (updated.IsFailure)
        {
            return updated;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
