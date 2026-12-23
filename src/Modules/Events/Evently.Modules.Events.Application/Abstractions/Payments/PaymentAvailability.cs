using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Payments;

namespace Evently.Modules.Events.Application.Abstractions.Payments;

public interface IPaymentConnectionReplicaStore
{
    Task ApplyAsync(
        Guid connectionId,
        Guid organizationId,
        int status,
        string supportedCurrencies,
        DateTime changedAtUtc,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PaymentConnectionReplica>> GetActiveAsync(Guid organizationId, CancellationToken cancellationToken);
}

/// <summary>Bound from <c>Events:Payments</c>.</summary>
public sealed class EventPaymentsOptions
{
    /// <summary>
    /// Set it to the same value as in Ticketing and Payments. When true, an organizer without an own gateway can't publish
    /// paid tickets; when false, Evently's platform gateway takes the payments of organizers without one.
    /// </summary>
    public bool RequireOrganizerConnection { get; init; }
}

public static class PaymentAvailability
{
    /// <summary>
    /// Buyers must be able to pay in the event's currency before paid tickets go on sale. Checkout decides again for
    /// every order; this check tells the organizer early instead of letting buyers run into it.
    /// </summary>
    public static Result Check(IReadOnlyList<PaymentConnectionReplica> active, string currency, bool requireOwnConnection)
    {
        if (active.Count == 0)
        {
            return requireOwnConnection ? Result.Failure(EventErrors.PaymentGatewayRequired) : Result.Success();
        }

        return active.Any(c => c.Accepts(currency))
            ? Result.Success()
            : Result.Failure(EventErrors.PaymentGatewayCurrency(currency));
    }
}
