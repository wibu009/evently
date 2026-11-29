using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Payments.Connections;
using Evently.Modules.Ticketing.Application.Payments.StartPayment;
using Evently.Modules.Ticketing.Application.Revenue.FeeAccounts;
using Evently.Modules.Ticketing.Application.Revenue.RecordSale;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Payments;

/// <summary>Sellers connect Stripe with one button: no keys are pasted or stored, and the fee is split at payment.</summary>
public class StripeConnectTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<PaymentConnectionResponse> ConnectStripeAsync(Guid organizationId)
    {
        Result<StripeConnectLinkResponse> link = await Sender.Send(new StartStripeConnectCommand(CommandHelpers.ActorId, organizationId));
        link.IsSuccess.Should().BeTrue();

        // The seller comes back from Stripe's onboarding pages.
        Result<PaymentConnectionResponse> refreshed = await Sender.Send(
            new RefreshStripeConnectCommand(CommandHelpers.ActorId, organizationId, link.Value.ConnectionId));
        refreshed.IsSuccess.Should().BeTrue();

        return refreshed.Value;
    }

    [Fact]
    public async Task PastingStripeKeys_IsRefused_InFavourOfConnect()
    {
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);

        Result<PaymentConnectionResponse> result = await Sender.Send(new CreatePaymentConnectionCommand(
            CommandHelpers.ActorId,
            organizationId,
            PaymentConnectionProvider.Stripe,
            PaymentConnectionMode.Test,
            "Stripe",
            ["USD"],
            new GatewayCredentialsInput("sk_test_123", "pk_test_123", "whsec_123", null, null, null, null, null)));

        result.Error.Should().Be(PaymentConnectionErrors.UseStripeConnect);
    }

    [Fact]
    public async Task ConnectingStripe_GoesLive_AfterOnboarding_WithoutStoringSecrets()
    {
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);

        PaymentConnectionResponse connection = await ConnectStripeAsync(organizationId);
        Result<StripeConnectLinkResponse> again = await Sender.Send(new StartStripeConnectCommand(CommandHelpers.ActorId, organizationId));

        connection.Status.Should().Be(nameof(PaymentConnectionStatus.Active));
        connection.Provider.Should().Be("stripe-connect");
        connection.ExternalAccountId.Should().StartWith("acct_");
        connection.PayoutDestination.Should().NotBeNullOrWhiteSpace();
        again.Error.Should().Be(PaymentConnectionErrors.DuplicateActiveConnection);

        PaymentConnection stored = await DbContext.Set<PaymentConnection>().AsNoTracking().SingleAsync(c => c.Id == connection.Id);
        stored.KeyHint.Should().NotContain("sk_");
    }

    [Fact]
    public async Task ConnectedStripe_SplitsEventlysFee_AtPayment_SoNothingIsInvoiced()
    {
        var organizationId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        // Above the yearly free allowance, so the sale carries a fee.
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 5m, organizationId, 12_000m, DateTime.UtcNow.AddDays(7));
        PaymentConnectionResponse connection = await ConnectStripeAsync(organizationId);

        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        (await Sender.Send(new AddItemToCartCommand(fan, tier, 1m))).IsSuccess.Should().BeTrue();
        Guid orderId = (await Sender.Send(new CreateOrderCommand(fan))).Value;
        Result<PaymentSessionResponse> session = await Sender.Send(new StartPaymentCommand(orderId, fan));
        await Sender.PayOrderAsync(PaymentSimulator, orderId, fan);
        (await Sender.Send(new RecordSaleCommand(orderId))).IsSuccess.Should().BeTrue();

        Payment payment = await DbContext.Set<Payment>().AsNoTracking().SingleAsync(p => p.OrderId == orderId);
        Result<OrganizationFeeAccountOverviewResponse> fees = await Sender.Send(new GetOrganizationFeeAccountQuery(CommandHelpers.ActorId, organizationId));

        payment.PaymentConnectionId.Should().Be(connection.Id);
        payment.PlatformFeeCollected.Should().BeGreaterThan(0);
        session.Value.StripeAccountId.Should().Be(connection.ExternalAccountId);
        session.Value.DirectToSeller.Should().BeTrue();
        fees.Value.Accounts.Should().NotContain(a => a.UnpaidFeeBalance > 0 || a.BillingBlocked);
    }

    [Fact]
    public async Task KeyBasedGateways_GetTheirWebhookRegistered_AndShowWhereMoneyLands()
    {
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);

        Result<PaymentConnectionResponse> connection = await Sender.Send(new CreatePaymentConnectionCommand(
            CommandHelpers.ActorId,
            organizationId,
            PaymentConnectionProvider.Fake,
            PaymentConnectionMode.Test,
            "Local",
            ["USD"],
            new GatewayCredentialsInput(null, null, "whsec_local", null, null, "fake_merchant_1", null, null)));

        Result<IReadOnlyList<PaymentConnectionResponse>> listed = await Sender.Send(
            new GetOrganizationPaymentConnectionsQuery(CommandHelpers.ActorId, organizationId));

        connection.IsSuccess.Should().BeTrue();
        listed.Value.Single().WebhookAutoRegistered.Should().BeTrue();
        listed.Value.Single().PayoutDestination.Should().Contain("****");
    }
}
