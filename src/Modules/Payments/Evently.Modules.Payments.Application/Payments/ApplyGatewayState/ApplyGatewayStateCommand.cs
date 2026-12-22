using Evently.Common.Application.Messaging;
using Evently.Modules.Payments.Application.Abstractions.Payments;

namespace Evently.Modules.Payments.Application.Payments.ApplyGatewayState;

public sealed record ApplyGatewayStateCommand(Guid PaymentId, GatewayPaymentState State) : ICommand<PaymentStatusResponse>;

public sealed record PaymentStatusResponse(
    Guid PaymentId,
    Guid OrderId,
    string PaymentStatus,
    string OrderStatus,
    string GatewayStatus,
    int FailedAttempts,
    string? FailureReason);
