using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Orders.RequestOrderCancellation;

/// <summary>
/// Asks the fulfilment saga to cancel an order: an unpaid order is released, a paid one is
/// refunded under the event's refund policy. <paramref name="CustomerId"/> null means an operator
/// request (backstage); otherwise only the order's owner may cancel it.
/// </summary>
public sealed record RequestOrderCancellationCommand(Guid OrderId, Guid? CustomerId, string? Reason) : ICommand;
