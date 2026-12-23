using Evently.Common.Application.Messaging;

namespace Evently.Modules.Payments.Application.Payments.RefundOrderPayment;

/// <summary>
/// Ticketing gives money of an order back: <paramref name="Amount"/>, or everything that is left when it names none.
/// </summary>
/// <param name="RefundId">Ticketing's id of the refund; asking twice with the same id refunds once.</param>
public sealed record RefundOrderPaymentCommand(Guid OrderId, string? Reason = null, Guid? RefundId = null, decimal? Amount = null) : ICommand;
