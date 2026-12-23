using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Events;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Events.Application.Abstractions.Payments;

/// <summary>Keeps paid tickets off sale while their buyers would have no way to pay for them.</summary>
public sealed class PaidTicketGate(IPaymentConnectionReplicaStore paymentConnections, IOptions<EventPaymentsOptions> options)
{
    public async Task<Result> CheckAsync(Event @event, CancellationToken cancellationToken) =>
        PaymentAvailability.Check(
            await paymentConnections.GetActiveAsync(@event.OrganizationId, cancellationToken),
            @event.Currency,
            options.Value.RequireOrganizerConnection);
}
