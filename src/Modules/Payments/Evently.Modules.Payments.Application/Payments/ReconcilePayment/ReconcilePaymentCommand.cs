using Evently.Common.Application.Messaging;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;

namespace Evently.Modules.Payments.Application.Payments.ReconcilePayment;

public sealed record ReconcilePaymentCommand(
    Guid? OrderId = null,
    Guid? CustomerId = null,
    string? TransactionReference = null,
    Guid? PaymentConnectionId = null) : ICommand<PaymentStatusResponse>;
