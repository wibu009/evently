using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Events;

namespace Evently.Modules.Payments.Application.Events.MarkEventCanceled;

public sealed record MarkEventCanceledCommand(Guid EventId) : ICommand;

internal sealed class MarkEventCanceledCommandHandler(IEventSaleWindowStore store)
    : ICommandHandler<MarkEventCanceledCommand>
{
    public async Task<Result> Handle(MarkEventCanceledCommand request, CancellationToken cancellationToken)
    {
        await store.MarkCanceledAsync(request.EventId, cancellationToken);

        return Result.Success();
    }
}
