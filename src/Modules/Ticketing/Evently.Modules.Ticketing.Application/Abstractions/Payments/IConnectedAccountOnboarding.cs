#pragma warning disable CA1055 // Onboarding links are returned as strings to the browser.

using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.Application.Abstractions.Payments;

/// <summary>Where a seller's connected Stripe account stands.</summary>
/// <param name="ChargesEnabled">Stripe lets the account take payments: the connection can go live.</param>
/// <param name="CurrentlyDue">What Stripe still needs from the seller, in Stripe's words.</param>
/// <param name="PayoutDestination">Where payouts go, masked (bank and last digits), when Stripe shares it.</param>
public sealed record ConnectedAccountState(
    string AccountId,
    bool ChargesEnabled,
    bool PayoutsEnabled,
    string? DisplayName,
    string? DefaultCurrency,
    IReadOnlyList<string> CurrentlyDue,
    string? PayoutDestination);

/// <summary>
/// Stripe Connect onboarding: Stripe collects the seller's identity and bank account on its own pages, Evently only
/// keeps the account id. Payments then use Evently's platform key on the seller's behalf.
/// </summary>
public interface IConnectedAccountOnboarding
{
    /// <summary>Connect is configured here (Stripe platform key with Connect, or the local fake in Development).</summary>
    bool IsAvailable { get; }

    PaymentConnectionMode Mode { get; }

    Task<string> CreateAccountAsync(Guid organizationId, SellerSnapshot? seller, CancellationToken cancellationToken = default);

    /// <summary>A one-time link to Stripe's onboarding pages that returns the seller to Studio.</summary>
    Task<string> CreateOnboardingLinkAsync(string accountId, Guid connectionId, CancellationToken cancellationToken = default);

    Task<ConnectedAccountState> GetAccountAsync(string accountId, CancellationToken cancellationToken = default);
}
