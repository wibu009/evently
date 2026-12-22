using Evently.Common.Application.Messaging;

namespace Evently.Modules.Payments.Application.Payments.CreatePayment;

public sealed record CreatePaymentCommand(
    Guid OrderId,
    Guid OrganizationId,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    string? Provider = null,
    Guid? PaymentConnectionId = null,
    decimal? PlatformFeeCollected = null,
    DateTime? PaymentDueUtc = null) : ICommand<Guid>;
