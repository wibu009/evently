using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;

namespace Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDetails;

internal sealed class UpdateTicketTypeDetailsCommandHandler(
    ITicketTypeRepository ticketTypeRepository,
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateTicketTypeDetailsCommand>
{
    public async Task<Result> Handle(UpdateTicketTypeDetailsCommand request, CancellationToken cancellationToken)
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

        Result result = ticketType.UpdateDetails(
            request.Description,
            request.Zone,
            request.CompareAtPrice,
            request.MaxPerOrder,
            [.. request.Perks.Select(p => new TicketPerk(p.Kind, p.Title, p.Detail, p.ImageUrl))]);

        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
