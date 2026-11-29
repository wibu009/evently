using Evently.Modules.Events.Domain.Events;

namespace Evently.Modules.Events.Application.Abstractions.Events;

public interface IEventRevisionRecorder
{
    Task RecordAsync(
        Event @event,
        string action,
        Guid actorId,
        string? clientIp = null,
        CancellationToken cancellationToken = default);
}
