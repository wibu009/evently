using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordRefund;

/// <param name="IsFinal">The refund that leaves nothing refundable: refunded tickets are taken off the sold count.</param>
public sealed record RecordRefundCommand(Guid PaymentId, Guid RefundId, decimal Amount, bool IsFinal) : ICommand;
