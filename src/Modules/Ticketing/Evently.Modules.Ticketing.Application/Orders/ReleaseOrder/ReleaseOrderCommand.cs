using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;

public enum ReleaseKind
{
    /// <summary>The payment deadline passed.</summary>
    Expire,

    /// <summary>The customer canceled before paying.</summary>
    Cancel
}

public enum ReleaseOutcome
{
    /// <summary>The order was closed now (stock release follows through the outbox).</summary>
    Released,

    /// <summary>The order was already closed earlier — nothing changed.</summary>
    AlreadyReleased,

    /// <summary>The gateway reported the money as captured: the order was paid instead of released.</summary>
    PaidInstead,

    /// <summary>The order is paid; releasing does not apply (it must be refunded).</summary>
    NotApplicable
}

/// <summary>
/// Closes an unpaid order. The gateway session is canceled first, so the customer can no
/// longer pay for seats that go back on sale. If the gateway reports that the customer paid
/// in the meantime, the payment is recorded and the order is NOT released.
/// </summary>
public sealed record ReleaseOrderCommand(Guid OrderId, ReleaseKind Kind, string? Reason) : ICommand<ReleaseOutcome>;
