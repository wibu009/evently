namespace Evently.Modules.Ticketing.Domain.Payments;

public enum PaymentConnectionProvider
{
    Fake = 0,
    Stripe = 1,
    PayOs = 2,
    VnPay = 3,

    /// <summary>
    /// The seller's own Stripe account connected through Stripe Connect (OAuth-style onboarding on Stripe).
    /// Evently stores only the account id: payments use the platform key on the seller's behalf.
    /// </summary>
    StripeConnect = 4
}

public enum PaymentConnectionMode
{
    Test = 0,
    Live = 1
}

public enum PaymentConnectionStatus
{
    PendingVerification = 0,
    Active = 1,
    NeedsAction = 2,
    Disabled = 3
}
