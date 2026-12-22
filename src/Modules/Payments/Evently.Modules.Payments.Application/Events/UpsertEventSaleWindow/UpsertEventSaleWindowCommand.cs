using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Events;

namespace Evently.Modules.Payments.Application.Events.UpsertEventSaleWindow;

public sealed record UpsertEventSaleWindowCommand(Guid EventId, Guid OrganizationId, DateTime StartAtUtc) : ICommand;

internal sealed class UpsertEventSaleWindowCommandHandler(IEventSaleWindowStore store)
    : ICommandHandler<UpsertEventSaleWindowCommand>
{
    public async Task<Result> Handle(UpsertEventSaleWindowCommand request, CancellationToken cancellationToken)
    {
        await store.UpsertAsync(request.EventId, request.OrganizationId, request.StartAtUtc, cancellationToken);

        return Result.Success();
    }
}
