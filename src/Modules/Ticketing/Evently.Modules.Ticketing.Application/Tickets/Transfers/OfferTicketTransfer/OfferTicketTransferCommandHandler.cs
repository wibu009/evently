using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.OfferTicketTransfer;

internal sealed class OfferTicketTransferCommandHandler(
    ITicketRepository ticketRepository,
    ITicketTransferRepository transferRepository,
    IEventRepository eventRepository,
    IDateTimeProvider dateTimeProvider,
    IOptions<TransferOptions> options,
    IUnitOfWork unitOfWork)
    : ICommandHandler<OfferTicketTransferCommand, Guid>
{
    public async Task<Result<Guid>> Handle(OfferTicketTransferCommand request, CancellationToken cancellationToken)
    {
        if (request.HolderVerifiedEmail is null)
        {
            return Result.Failure<Guid>(TicketTransferErrors.EmailNotVerified);
        }

        Ticket? ticket = await ticketRepository.GetAsync(request.TicketId, cancellationToken);

        // Only the holder may offer; anyone else sees "not found" so ids can't be probed.
        if (ticket is null || ticket.CustomerId != request.CustomerId)
        {
            return Result.Failure<Guid>(TicketErrors.NotFound(request.TicketId));
        }

        Event? @event = await eventRepository.GetAsync(ticket.EventId, cancellationToken);
        if (@event is null || @event.Canceled)
        {
            return Result.Failure<Guid>(TicketErrors.CannotTransferArchivedTicket);
        }

        if (@event.TakenDown)
        {
            return Result.Failure<Guid>(TicketTransferErrors.EventTakenDown);
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        TicketTransfer? pending = await transferRepository.GetPendingAsync(ticket.Id, cancellationToken);
        if (pending is not null)
        {
            if (pending.IsOpen(utcNow))
            {
                return Result.Failure<Guid>(TicketTransferErrors.AlreadyPending);
            }

            // Past its deadline but not yet closed by the job: close it first (one pending row per ticket).
            pending.Expire(utcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Result<TicketTransfer> offer = TicketTransfer.Offer(
            ticket,
            request.HolderVerifiedEmail,
            request.RecipientEmail,
            request.Message,
            @event.StartAtUtc,
            utcNow,
            TimeSpan.FromHours(options.Value.OfferLifetimeHours),
            TimeSpan.FromHours(options.Value.LockBeforeStartHours));

        if (offer.IsFailure)
        {
            return Result.Failure<Guid>(offer.Error);
        }

        transferRepository.Insert(offer.Value);

        // A concurrent second offer for the same ticket trips the partial unique index.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return offer.Value.Id;
    }
}
