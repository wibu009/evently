using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordRefund;

/// <summary>Books a refund into the organization's revenue ledger (idempotent by <paramref name="RefundId"/>).</summary>
/// <param name="PaymentId">Null for a free order, which has no payment; then <paramref name="OrderId"/> says which one it is.</param>
public sealed record RecordRefundCommand(
    Guid? PaymentId,
    Guid RefundId,
    decimal Amount,
    RefundSource Source = RefundSource.Evently,
    Guid? OrderId = null) : ICommand;
