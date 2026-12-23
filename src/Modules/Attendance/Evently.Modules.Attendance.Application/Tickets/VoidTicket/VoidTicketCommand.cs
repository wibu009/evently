using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Attendance.Application.Abstractions.Data;
using Evently.Modules.Attendance.Domain.Tickets;
using FluentValidation;

namespace Evently.Modules.Attendance.Application.Tickets.VoidTicket;

/// <summary>The ticket was given back in Ticketing: it opens no door anymore.</summary>
public sealed record VoidTicketCommand(Guid TicketId) : ICommand;

internal sealed class VoidTicketCommandValidator : AbstractValidator<VoidTicketCommand>
{
    public VoidTicketCommandValidator() => RuleFor(c => c.TicketId).NotEmpty();
}

internal sealed class VoidTicketCommandHandler(
    ITicketRepository ticketRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<VoidTicketCommand>
{
    public async Task<Result> Handle(VoidTicketCommand request, CancellationToken cancellationToken)
    {
        // Missing means its creation is still on the way: failing makes the message come again.
        Ticket? ticket = await ticketRepository.GetAsync(request.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Result.Failure(TicketErrors.NotFound);
        }

        ticket.Void(dateTimeProvider.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
