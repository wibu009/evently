using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Events;

namespace Evently.Modules.Payments.Application.Events.MarkEventTakenDown;

public sealed record MarkEventTakenDownCommand(Guid EventId) : ICommand;

internal sealed class MarkEventTakenDownCommandHandler(IEventSaleWindowStore store)
    : ICommandHandler<MarkEventTakenDownCommand>
{
    public async Task<Result> Handle(MarkEventTakenDownCommand request, CancellationToken cancellationToken)
    {
        await store.MarkTakenDownAsync(request.EventId, cancellationToken);

        return Result.Success();
    }
}
