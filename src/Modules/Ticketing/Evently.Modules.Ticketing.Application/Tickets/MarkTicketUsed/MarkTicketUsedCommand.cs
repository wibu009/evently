using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Tickets;
using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Tickets.MarkTicketUsed;

/// <summary>A ticket was used at the door: from now on only the organizer can refund it.</summary>
public sealed record MarkTicketUsedCommand(Guid TicketId, DateTime UsedAtUtc) : ICommand;

internal sealed class MarkTicketUsedCommandValidator : AbstractValidator<MarkTicketUsedCommand>
{
    public MarkTicketUsedCommandValidator() => RuleFor(c => c.TicketId).NotEmpty();
}

internal sealed class MarkTicketUsedCommandHandler(ITicketRepository ticketRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<MarkTicketUsedCommand>
{
    public async Task<Result> Handle(MarkTicketUsedCommand request, CancellationToken cancellationToken)
    {
        Ticket? ticket = await ticketRepository.GetAsync(request.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Result.Failure(TicketErrors.NotFound(request.TicketId));
        }

        ticket.MarkUsed(request.UsedAtUtc);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
