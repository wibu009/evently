using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Payments.StartPayment;

/// <summary>
/// Opens (or resumes) the gateway session the customer uses to pay a pending order.
/// The amount always comes from the order created at checkout — never from the client.
/// </summary>
public sealed record StartPaymentCommand(Guid OrderId, Guid CustomerId) : ICommand<PaymentSessionResponse>;

public sealed record PaymentSessionResponse(
    Guid PaymentId,
    Guid OrderId,
    string Provider,
    string ClientSecret,
    decimal Amount,
    string Currency,
    DateTime? PaymentDueUtc,
    string GatewayStatus,
    int FailedAttempts,
    string? FailureReason);
