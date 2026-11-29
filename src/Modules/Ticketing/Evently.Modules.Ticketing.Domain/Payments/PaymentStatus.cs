namespace Evently.Modules.Ticketing.Domain.Payments;

public enum PaymentStatus
{
    /// <summary>Awaiting the customer; declined attempts keep the payment pending.</summary>
    Pending = 0,

    /// <summary>The gateway captured the money.</summary>
    Succeeded = 1,

    /// <summary>Legacy terminal failure (auto-charge era). New payments never enter this state.</summary>
    Failed = 2,

    /// <summary>The order closed unpaid; the gateway session was canceled.</summary>
    Canceled = 3
}
