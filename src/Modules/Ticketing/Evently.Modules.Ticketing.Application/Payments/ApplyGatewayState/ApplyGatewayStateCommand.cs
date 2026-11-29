using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;

namespace Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;

/// <summary>
/// Records a payment state that was read from the gateway itself (never from the browser).
/// The single entry point for webhooks, manual reconciliation and the local fake gateway.
/// </summary>
public sealed record ApplyGatewayStateCommand(Guid PaymentId, GatewayPaymentState State) : ICommand<PaymentStatusResponse>;

public sealed record PaymentStatusResponse(
    Guid PaymentId,
    Guid OrderId,
    string PaymentStatus,
    string OrderStatus,
    string GatewayStatus,
    int FailedAttempts,
    string? FailureReason);
