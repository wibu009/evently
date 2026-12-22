using Evently.Common.Application.Messaging;

namespace Evently.Modules.Payments.Application.Payments.RefundOrderPayment;

public sealed record RefundOrderPaymentCommand(Guid OrderId, string? Reason = null) : ICommand;
