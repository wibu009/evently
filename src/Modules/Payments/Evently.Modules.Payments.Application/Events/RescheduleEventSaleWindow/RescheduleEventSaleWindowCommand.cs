using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Events;

namespace Evently.Modules.Payments.Application.Events.RescheduleEventSaleWindow;

public sealed record RescheduleEventSaleWindowCommand(Guid EventId, DateTime StartAtUtc) : ICommand;

internal sealed class RescheduleEventSaleWindowCommandHandler(IEventSaleWindowStore store)
    : ICommandHandler<RescheduleEventSaleWindowCommand>
{
    public async Task<Result> Handle(RescheduleEventSaleWindowCommand request, CancellationToken cancellationToken)
    {
        await store.RescheduleAsync(request.EventId, request.StartAtUtc, cancellationToken);

        return Result.Success();
    }
}
