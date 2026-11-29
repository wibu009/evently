using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;

namespace Evently.Modules.Ticketing.Application.TicketTypes.UpdateOrderLimit;

public sealed record UpdateTicketTypeOrderLimitCommand(Guid TicketTypeId, int MaxPerOrder) : ICommand;

internal sealed class UpdateTicketTypeOrderLimitCommandHandler(ITicketTypeRepository ticketTypeRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateTicketTypeOrderLimitCommand>
{
    public async Task<Result> Handle(UpdateTicketTypeOrderLimitCommand request, CancellationToken cancellationToken)
    {
        TicketType? ticketType = await ticketTypeRepository.GetAsync(request.TicketTypeId, cancellationToken);
        if (ticketType is null)
        {
            // Tiers of unpublished events are not replicated yet; publishing carries the current limit.
            return Result.Success();
        }

        ticketType.UpdateMaxPerOrder(request.MaxPerOrder);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
