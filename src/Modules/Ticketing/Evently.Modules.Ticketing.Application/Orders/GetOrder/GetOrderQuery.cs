using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Orders.GetOrder;

/// <summary>
/// Reads an order. <paramref name="CustomerId"/> scopes the read to the order's owner:
/// every customer-facing endpoint MUST pass it, so another customer's order reads as 404.
/// Only internal callers (domain/integration handlers) omit it.
/// </summary>
public sealed record GetOrderQuery(Guid OrderId, Guid? CustomerId = null) : IQuery<OrderResponse>;
