using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;

namespace Evently.Modules.Ticketing.Application.Payments.ReconcilePayment;

/// <summary>
/// Re-reads a payment's state from the gateway and records it. Used after the customer
/// confirms in the browser (so local setups work without webhooks) and by verified webhooks.
/// Exactly one of the selectors is used:
/// <list type="bullet">
/// <item><see cref="OrderId"/> + <see cref="CustomerId"/>: the customer's own order.</item>
/// <item><see cref="TransactionReference"/>: a gateway id delivered by a signature-verified webhook, looked up
/// only among the payments of <see cref="PaymentConnectionId"/> (null = the platform gateway). Gateway ids are
/// only unique per merchant account, and a webhook signed by one seller's secret must not touch another's payment.</item>
/// </list>
/// </summary>
public sealed record ReconcilePaymentCommand(
    Guid? OrderId = null,
    Guid? CustomerId = null,
    string? TransactionReference = null,
    Guid? PaymentConnectionId = null) : ICommand<PaymentStatusResponse>;
