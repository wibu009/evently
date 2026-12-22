namespace Evently.Modules.Payments.Application.Abstractions.Events;

public interface IEventSaleWindowStore
{
    Task UpsertAsync(Guid eventId, Guid organizationId, DateTime startAtUtc, CancellationToken cancellationToken);

    Task RescheduleAsync(Guid eventId, DateTime startAtUtc, CancellationToken cancellationToken);

    Task MarkCanceledAsync(Guid eventId, CancellationToken cancellationToken);

    Task MarkTakenDownAsync(Guid eventId, CancellationToken cancellationToken);
}
