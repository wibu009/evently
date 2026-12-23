using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Application.Abstractions.Payments;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;

namespace Evently.Modules.Events.Application.TicketTypes.CreateTicketType;

internal sealed class CreateTicketTypeCommandHandler(
    IEventRepository eventRepository,
    ITicketTypeRepository ticketTypeRepository,
    IOrganizationSalesSnapshotReader salesSnapshotReader,
    PaidTicketGate paidTicketGate,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateTicketTypeCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateTicketTypeCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);

        if (@event is null)
        {
            return Result.Failure<Guid>(EventErrors.NotFound(request.EventId));
        }

        if (@event.LegalHold || @event.Status == EventStatus.TakenDown)
        {
            return Result.Failure<Guid>(EventErrors.UnderLegalHold);
        }

        // The client names the currency its price is meant in: a stale form must not sell 20 USD as 20 VND.
        if (!Currencies.AreSame(request.Currency, @event.Currency))
        {
            return Result.Failure<Guid>(TicketTypeErrors.CurrencyMismatch(@event.Currency));
        }

        // It goes on sale at once, so it needs what publishing would have asked for.
        if (@event.Status == EventStatus.Published && request.Price > decimal.Zero)
        {
            Result payable = await paidTicketGate.CheckAsync(@event, cancellationToken);
            if (payable.IsFailure)
            {
                return Result.Failure<Guid>(payable.Error);
            }
        }

        OrganizationSalesSnapshot? snapshot = await salesSnapshotReader.ForEventAsync(@event.Id, cancellationToken);
        if (snapshot is not null)
        {
            Result withinLimits = OrganizationSalesLimits.Check(
                snapshot,
                publishing: false,
                request.Price > 0 ? request.Price * request.Quantity : 0,
                @event.Currency);
            if (withinLimits.IsFailure)
            {
                return Result.Failure<Guid>(withinLimits.Error);
            }
        }

        Result<TicketType> ticketType = TicketType.Create(@event, request.Name, request.Price, request.Quantity);
        if (ticketType.IsFailure)
        {
            return Result.Failure<Guid>(ticketType.Error);
        }

        ticketTypeRepository.Insert(ticketType.Value);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ticketType.Value.Id;
    }
}
