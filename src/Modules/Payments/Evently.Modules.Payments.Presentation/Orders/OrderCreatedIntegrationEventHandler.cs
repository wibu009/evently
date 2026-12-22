using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Payments.CreatePayment;
using Evently.Modules.Ticketing.IntegrationEvents.Orders;
using MediatR;

namespace Evently.Modules.Payments.Presentation.Orders;

internal sealed class OrderCreatedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrderCreatedIntegrationEvent>
{
    public override async Task Handle(OrderCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (integrationEvent.OrganizationId == Guid.Empty || string.IsNullOrWhiteSpace(integrationEvent.Currency))
        {
            return;
        }

        string? provider = string.IsNullOrWhiteSpace(integrationEvent.PaymentProvider)
            ? null
            : integrationEvent.PaymentProvider;

        Result<Guid> result = await sender.Send(
            new CreatePaymentCommand(
                integrationEvent.OrderId,
                integrationEvent.OrganizationId,
                integrationEvent.CustomerId,
                integrationEvent.TotalPrice,
                integrationEvent.Currency,
                provider,
                integrationEvent.PaymentConnectionId,
                integrationEvent.PlatformFeeCollected),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(CreatePaymentCommand), result.Error);
        }
    }
}
