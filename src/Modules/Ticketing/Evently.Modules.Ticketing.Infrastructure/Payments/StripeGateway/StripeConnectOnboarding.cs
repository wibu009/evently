using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Payments;
using Microsoft.Extensions.Options;
using Stripe;

namespace Evently.Modules.Ticketing.Infrastructure.Payments.StripeGateway;

/// <summary>
/// Stripe Connect with Standard-type accounts: the seller owns the account (their dashboard, their bank, their
/// disputes) and Stripe runs identity checks. Evently keeps only the account id and charges on the seller's behalf.
/// </summary>
internal sealed class StripeConnectOnboarding(IStripeClient stripeClient, IOptions<PaymentsOptions> options) : IConnectedAccountOnboarding
{
    public bool IsAvailable => options.Value.StripeConnect.Enabled;

    public PaymentConnectionMode Mode => options.Value.Stripe.IsTestMode ? PaymentConnectionMode.Test : PaymentConnectionMode.Live;

    public async Task<string> CreateAccountAsync(Guid organizationId, SellerSnapshot? seller, CancellationToken cancellationToken = default)
    {
        Account account = await new AccountService(stripeClient).CreateAsync(
            new AccountCreateOptions
            {
                Type = "standard",
                Country = seller?.CountryCode,
                Email = seller?.BillingEmail,
                BusinessProfile = new AccountBusinessProfileOptions { Name = seller?.OrganizationName },
                Metadata = new Dictionary<string, string> { ["organization_id"] = organizationId.ToString() }
            },
            new RequestOptions { IdempotencyKey = $"evently-connect-{organizationId:N}-{DateTime.UtcNow:yyyyMMddHH}" },
            cancellationToken);

        return account.Id;
    }

    public async Task<string> CreateOnboardingLinkAsync(string accountId, Guid connectionId, CancellationToken cancellationToken = default)
    {
        string studio = options.Value.StudioUrl.TrimEnd('/');
        AccountLink link = await new AccountLinkService(stripeClient).CreateAsync(
            new AccountLinkCreateOptions
            {
                Account = accountId,
                Type = "account_onboarding",
                ReturnUrl = $"{studio}/payments?stripe=return&connection={connectionId}",
                RefreshUrl = $"{studio}/payments?stripe=refresh&connection={connectionId}"
            },
            cancellationToken: cancellationToken);

        return link.Url;
    }

    public async Task<ConnectedAccountState> GetAccountAsync(string accountId, CancellationToken cancellationToken = default)
    {
        Account account;
        try
        {
            account = await new AccountService(stripeClient).GetAsync(accountId, cancellationToken: cancellationToken);
        }
        catch (StripeException ex) when (ex.HttpStatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            // The seller disconnected Evently from their Stripe dashboard: no more charges on their behalf.
            return new ConnectedAccountState(accountId, false, false, null, null, ["reconnect the account to Evently"], null);
        }

        return new ConnectedAccountState(
            account.Id,
            account.ChargesEnabled,
            account.PayoutsEnabled,
            account.BusinessProfile?.Name ?? account.Settings?.Dashboard?.DisplayName ?? account.Email,
            account.DefaultCurrency?.ToUpperInvariant(),
            account.Requirements?.CurrentlyDue ?? [],
            account.PayoutsEnabled ? "Stripe payouts to the seller's bank account" : null);
    }
}

/// <summary>
/// Development stand-in: "onboarding" finishes at once and charges go through the local fake gateway, so the whole
/// Connect flow can be clicked through without a Stripe account.
/// </summary>
internal sealed class FakeConnectedAccountOnboarding(IOptions<PaymentsOptions> options) : IConnectedAccountOnboarding
{
    public bool IsAvailable => true;

    public PaymentConnectionMode Mode => PaymentConnectionMode.Test;

    public Task<string> CreateAccountAsync(Guid organizationId, SellerSnapshot? seller, CancellationToken cancellationToken = default) =>
        Task.FromResult($"acct_fake{organizationId:N}"[..24]);

    public Task<string> CreateOnboardingLinkAsync(string accountId, Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult($"{options.Value.StudioUrl.TrimEnd('/')}/payments?stripe=return&connection={connectionId}");

    public Task<ConnectedAccountState> GetAccountAsync(string accountId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ConnectedAccountState(accountId, true, true, "Test Stripe account", "USD", [], "Test bank ****4242"));
}
