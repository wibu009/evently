namespace Evently.Modules.Events.Domain.Events;

public interface IEventRepository
{
    Task<Event?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Event?> GetWithImagesAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Stores the event's new currency if it is still a draft; the tiers follow in the database.</summary>
    Task<bool> TrySaveDraftCurrencyAsync(Event @event, CancellationToken cancellationToken);

    void Insert(Event @event);
}
