#pragma warning disable CA1055 // Onboarding links are returned as strings to the browser.

using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Domain.Payments;

namespace Evently.Modules.Payments.Application.Abstractions.Payments;

/// <summary>Where a seller's connected Stripe account stands.</summary>
public sealed record ConnectedAccountState(
    string AccountId,
    bool ChargesEnabled,
    bool PayoutsEnabled,
    string? DisplayName,
    string? DefaultCurrency,
    IReadOnlyList<string> CurrentlyDue,
    string? PayoutDestination);

public interface IConnectedAccountOnboarding
{
    bool IsAvailable { get; }

    PaymentConnectionMode Mode { get; }

    Task<string> CreateAccountAsync(Guid organizationId, SellerSnapshot? seller, CancellationToken cancellationToken = default);

    Task<string> CreateOnboardingLinkAsync(string accountId, Guid connectionId, CancellationToken cancellationToken = default);

    Task<ConnectedAccountState> GetAccountAsync(string accountId, CancellationToken cancellationToken = default);
}
