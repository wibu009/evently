using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;

namespace Evently.Modules.Events.Application.TicketTypes.CreateTicketType;

internal sealed class CreateTicketTypeCommandHandler(
    IEventRepository eventRepository,
    ITicketTypeRepository ticketTypeRepository,
    IOrganizationSalesSnapshotReader salesSnapshotReader,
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

        OrganizationSalesSnapshot? snapshot = await salesSnapshotReader.ForEventAsync(@event.Id, cancellationToken);
        if (snapshot is not null)
        {
            Result withinLimits = OrganizationSalesLimits.Check(
                snapshot,
                publishing: false,
                request.Price > 0 ? request.Price * request.Quantity : 0,
                request.Currency);
            if (withinLimits.IsFailure)
            {
                return Result.Failure<Guid>(withinLimits.Error);
            }
        }

        var ticketType = TicketType.Create(@event, request.Name, request.Price, request.Currency, request.Quantity);
        ticketTypeRepository.Insert(ticketType);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ticketType.Id;
    }
}
