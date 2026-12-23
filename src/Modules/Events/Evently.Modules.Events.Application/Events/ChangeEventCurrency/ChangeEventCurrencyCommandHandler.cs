using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Events;

namespace Evently.Modules.Events.Application.Events.ChangeEventCurrency;

internal sealed class ChangeEventCurrencyCommandHandler(IEventRepository eventRepository)
    : ICommandHandler<ChangeEventCurrencyCommand>
{
    public async Task<Result> Handle(ChangeEventCurrencyCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        Result changed = @event.ChangeCurrency(request.Currency);
        if (changed.IsFailure)
        {
            return changed;
        }

        // Written only while the event is still a draft in the database: publishing at the same moment wins.
        return await eventRepository.TrySaveDraftCurrencyAsync(@event, cancellationToken)
            ? Result.Success()
            : Result.Failure(EventErrors.CurrencyLocked);
    }
}
