using Evently.Common.Application.EventBus;

namespace Evently.Common.Infrastructure.EventBus;

/// <summary>
/// The Console host is not connected to the message bus: a staff command writes its domain events to the module's outbox and
/// the host that owns the module publishes them. Reaching this is a wiring mistake, so it fails loudly.
/// </summary>
internal sealed class UnavailableEventBus : IEventBus
{
    public Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default) where T : IIntegrationEvent =>
        throw new InvalidOperationException($"The Console host does not publish integration events ({typeof(T).Name}).");
}
