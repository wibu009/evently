using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Tickets;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.AcceptTicketTransfer;

internal sealed class AcceptTicketTransferCommandHandler(
    ITicketTransferRepository transferRepository,
    ITicketRepository ticketRepository,
    IEventRepository eventRepository,
    ICustomerRepository customerRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AcceptTicketTransferCommand>
{
    public async Task<Result> Handle(AcceptTicketTransferCommand request, CancellationToken cancellationToken)
    {
        if (request.VerifiedEmail is null)
        {
            return Result.Failure(TicketTransferErrors.EmailNotVerified);
        }

        TicketTransfer? transfer = await transferRepository.GetAsync(request.TransferId, cancellationToken);
        if (transfer is null || !transfer.IsAddressedTo(request.VerifiedEmail))
        {
            return Result.Failure(TicketTransferErrors.NotFound);
        }

        Ticket? ticket = await ticketRepository.GetAsync(transfer.TicketId, cancellationToken);
        Customer? holder = await customerRepository.GetAsync(transfer.FromCustomerId, cancellationToken);
        Customer? recipient = await customerRepository.GetAsync(request.CustomerId, cancellationToken);
        if (ticket is null || holder is null || recipient is null)
        {
            return Result.Failure(TicketTransferErrors.NoLongerOpen);
        }

        Event? @event = await eventRepository.GetAsync(ticket.EventId, cancellationToken);
        if (@event is { TakenDown: true })
        {
            return Result.Failure(TicketTransferErrors.EventTakenDown);
        }

        Result accepted = transfer.Accept(ticket, recipient, holder, dateTimeProvider.UtcNow);
        if (accepted.IsFailure)
        {
            return accepted;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
