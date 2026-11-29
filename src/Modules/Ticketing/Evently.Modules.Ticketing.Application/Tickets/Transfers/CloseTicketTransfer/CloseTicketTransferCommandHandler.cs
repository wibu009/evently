using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Tickets;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.CloseTicketTransfer;

internal sealed class CloseTicketTransferCommandHandler(
    ITicketTransferRepository transferRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CloseTicketTransferCommand>
{
    public async Task<Result> Handle(CloseTicketTransferCommand request, CancellationToken cancellationToken)
    {
        TicketTransfer? transfer = await transferRepository.GetAsync(request.TransferId, cancellationToken);

        bool allowed = transfer is not null && (request.Action == CloseTransferAction.Cancel
            ? transfer.FromCustomerId == request.CustomerId
            : transfer.IsAddressedTo(request.VerifiedEmail));
        if (!allowed)
        {
            return Result.Failure(TicketTransferErrors.NotFound);
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        Result result = request.Action == CloseTransferAction.Cancel ? transfer!.Cancel(utcNow) : transfer!.Decline(utcNow);
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
