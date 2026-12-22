using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationEvents.Payments;

namespace Evently.Modules.Payments.Application.Payments.IntegrationEventPublishers;

internal static class PaymentConnectionIntegrationEventPublisher
{
    internal static async Task PublishAsync(
        Guid eventId,
        DateTime occurredOnUtc,
        Guid connectionId,
        IPaymentConnectionRepository connectionRepository,
        IPaymentGatewayResolver gatewayResolver,
        IEventBus eventBus,
        CancellationToken cancellationToken)
    {
        PaymentConnection? connection = await connectionRepository.GetAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return;
        }

        string providerKey = PaymentConnection.ProviderKey(connection.Provider);
        bool splitsFee = connection.Provider == PaymentConnectionProvider.StripeConnect ||
            (connection.Provider == PaymentConnectionProvider.Fake && gatewayResolver.IsProviderAvailable(PaymentConnectionProvider.StripeConnect));

        await eventBus.PublishAsync(
            new PaymentConnectionChangedIntegrationEvent(
                eventId,
                occurredOnUtc,
                connection.Id,
                connection.OrganizationId,
                providerKey,
                (int)connection.Mode,
                (int)connection.Status,
                connection.SupportedCurrencies,
                splitsFee,
                connection.ActiveFromUtc),
            cancellationToken);
    }
}

internal sealed class PaymentConnectionCreatedDomainEventHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IEventBus eventBus) : DomainEventHandler<PaymentConnectionCreatedDomainEvent>
{
    public override Task Handle(PaymentConnectionCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        PaymentConnectionIntegrationEventPublisher.PublishAsync(
            domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.ConnectionId, connectionRepository, gatewayResolver, eventBus, cancellationToken);
}

internal sealed class PaymentConnectionVerifiedDomainEventHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IEventBus eventBus) : DomainEventHandler<PaymentConnectionVerifiedDomainEvent>
{
    public override Task Handle(PaymentConnectionVerifiedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        PaymentConnectionIntegrationEventPublisher.PublishAsync(
            domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.ConnectionId, connectionRepository, gatewayResolver, eventBus, cancellationToken);
}

internal sealed class PaymentConnectionRotatedDomainEventHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IEventBus eventBus) : DomainEventHandler<PaymentConnectionRotatedDomainEvent>
{
    public override Task Handle(PaymentConnectionRotatedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        PaymentConnectionIntegrationEventPublisher.PublishAsync(
            domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.ConnectionId, connectionRepository, gatewayResolver, eventBus, cancellationToken);
}

internal sealed class PaymentConnectionDegradedDomainEventHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IEventBus eventBus) : DomainEventHandler<PaymentConnectionDegradedDomainEvent>
{
    public override Task Handle(PaymentConnectionDegradedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        PaymentConnectionIntegrationEventPublisher.PublishAsync(
            domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.ConnectionId, connectionRepository, gatewayResolver, eventBus, cancellationToken);
}

internal sealed class PaymentConnectionAwaitingSellerDomainEventHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IEventBus eventBus) : DomainEventHandler<PaymentConnectionAwaitingSellerDomainEvent>
{
    public override Task Handle(PaymentConnectionAwaitingSellerDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        PaymentConnectionIntegrationEventPublisher.PublishAsync(
            domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.ConnectionId, connectionRepository, gatewayResolver, eventBus, cancellationToken);
}

internal sealed class PaymentConnectionDisabledDomainEventHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IEventBus eventBus) : DomainEventHandler<PaymentConnectionDisabledDomainEvent>
{
    public override Task Handle(PaymentConnectionDisabledDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        PaymentConnectionIntegrationEventPublisher.PublishAsync(
            domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.ConnectionId, connectionRepository, gatewayResolver, eventBus, cancellationToken);
}

internal sealed class PaymentConnectionAlertDomainEventHandler(IPaymentConnectionRepository connectionRepository, IEventBus eventBus)
    : DomainEventHandler<PaymentConnectionAlertDomainEvent>
{
    public override async Task Handle(PaymentConnectionAlertDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        PaymentConnection? connection = await connectionRepository.GetAsync(domainEvent.ConnectionId, cancellationToken);
        if (connection is null)
        {
            return;
        }

        await eventBus.PublishAsync(
            new PaymentConnectionAlertIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                connection.OrganizationId,
                (int)domainEvent.Alert,
                connection.DisplayLabel,
                connection.ActiveFromUtc),
            cancellationToken);
    }
}
