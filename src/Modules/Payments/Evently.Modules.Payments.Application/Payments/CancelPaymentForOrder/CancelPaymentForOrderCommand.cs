using Evently.Common.Application.Messaging;

namespace Evently.Modules.Payments.Application.Payments.CancelPaymentForOrder;

public enum CancelPaymentOutcome
{
    Canceled = 0,
    AlreadyPaid = 1,
    StillProcessing = 2,
    NotFound = 3
}

public sealed record CancelPaymentForOrderResponse(CancelPaymentOutcome Outcome);

public sealed record CancelPaymentForOrderCommand(Guid OrderId) : ICommand<CancelPaymentForOrderResponse>;
