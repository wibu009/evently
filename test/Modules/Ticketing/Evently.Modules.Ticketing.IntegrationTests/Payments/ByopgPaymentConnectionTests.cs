using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Events.TakeDownEvent;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Payments.Connections;
using Evently.Modules.Ticketing.Application.Payments.StartPayment;
using Evently.Modules.Ticketing.Application.Revenue.FeeAccounts;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Payments;

public class ByopgPaymentConnectionTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly GatewayCredentialsInput ValidFakeCreds = new(
        SecretKey: null,
        PublishableKey: null,
        WebhookSecret: "whsec_test_1",
        ConnectedAccountId: null,
        ClientId: null,
        ApiKey: "fake_live_123456",
        ChecksumKey: null,
        TerminalCode: null);

    [Fact]
    public async Task PaymentConnection_ShouldDryRunVerify_RotateWithOverlap_AndRejectInvalidCredentials()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId);
        await Sender.SetSellerAsync(orgId, canSellPaidTickets: true);

        Result<PaymentConnectionResponse> invalid = await Sender.Send(new CreatePaymentConnectionCommand(
            CommandHelpers.ActorId,
            orgId,
            PaymentConnectionProvider.Fake,
            PaymentConnectionMode.Test,
            "Broken Sandbox",
            ["USD"],
            ValidFakeCreds with { ApiKey = "invalid_secret" }));

        invalid.IsFailure.Should().BeTrue();
        invalid.Error.Should().Be(PaymentConnectionErrors.VerificationFailed("API key was rejected by the gateway dry-run check."));

        Result<PaymentConnectionResponse> created = await Sender.Send(new CreatePaymentConnectionCommand(
            CommandHelpers.ActorId,
            orgId,
            PaymentConnectionProvider.Fake,
            PaymentConnectionMode.Test,
            "Org Sandbox",
            ["USD", "EUR"],
            ValidFakeCreds));

        created.IsSuccess.Should().BeTrue();
        created.Value.Status.Should().Be(nameof(PaymentConnectionStatus.Active));
        created.Value.KeyVersion.Should().Be(1);
        created.Value.WebhookUrl.Should().Contain(created.Value.Id.ToString());

        Result<PaymentConnectionResponse> rotated = await Sender.Send(new RotatePaymentConnectionCommand(
            CommandHelpers.ActorId,
            orgId,
            created.Value.Id,
            ValidFakeCreds with { ApiKey = "fake_live_789012", WebhookSecret = "whsec_test_2" }));

        rotated.IsSuccess.Should().BeTrue();
        rotated.Value.KeyVersion.Should().Be(2);

        PaymentConnection stored = await DbContext.Set<PaymentConnection>()
            .AsNoTracking()
            .SingleAsync(c => c.Id == created.Value.Id);
        stored.PreviousWebhookSecretEncrypted.Should().NotBeNullOrWhiteSpace();
        stored.PreviousWebhookSecretExpiresAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Checkout_ShouldBindPaymentToOrganizationConnection_AndBlockWhenFeeAccountIsBlocked()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        var eventId = Guid.CreateVersion7();
        var ticketTypeId = Guid.CreateVersion7();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        await Sender.CreateEventWithTicketTypeAsync(eventId, ticketTypeId, 10m, orgId, 50m);

        Result<PaymentConnectionResponse> conn = await Sender.Send(new CreatePaymentConnectionCommand(
            CommandHelpers.ActorId,
            orgId,
            PaymentConnectionProvider.Fake,
            PaymentConnectionMode.Test,
            "Direct Fake",
            ["USD"],
            ValidFakeCreds));
        conn.IsSuccess.Should().BeTrue();

        (await Sender.Send(new AddItemToCartCommand(customerId, ticketTypeId, 1m))).IsSuccess.Should().BeTrue();
        Result<Guid> order = await Sender.Send(new CreateOrderCommand(customerId));
        order.IsSuccess.Should().BeTrue();

        Result<PaymentSessionResponse> session = await Sender.Send(new StartPaymentCommand(order.Value, customerId));
        session.IsSuccess.Should().BeTrue();

        Payment payment = await DbContext.Set<Payment>()
            .AsNoTracking()
            .SingleAsync(p => p.OrderId == order.Value);
        payment.PaymentConnectionId.Should().Be(conn.Value.Id);

        Result<FeeAccountResponse> topUp = await Sender.Send(new TopUpFeeCreditsCommand(
            CommandHelpers.ActorId, orgId, "USD", 25m, "TOPUP-001"));
        topUp.IsSuccess.Should().BeTrue();
        topUp.Value.CreditBalance.Should().Be(25m);

        var account = SellerFeeAccount.Create(orgId, "EUR", FeeBillingMode.PrepaidCredits, DateTime.UtcNow);
        account.RecordFeeAccrued(10m, isVerified: false, autoSettled: false, DateTime.UtcNow);
        account.BillingBlocked.Should().BeTrue();
        DbContext.Add(account);
        await DbContext.SaveChangesAsync();

        Guid secondCustomer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Result blockedAdd = await Sender.Send(new AddItemToCartCommand(secondCustomer, ticketTypeId, 1m));
        blockedAdd.Error.Should().Be(CartErrors.OrganizerBillingBlocked);
    }

    [Fact]
    public async Task TakeDownEvent_ShouldFreezeSalesInTicketing()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        var eventId = Guid.CreateVersion7();
        var ticketTypeId = Guid.CreateVersion7();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        await Sender.CreateEventWithTicketTypeAsync(eventId, ticketTypeId, 5m, orgId, 30m);

        Result takedown = await Sender.Send(new TakeDownEventCommand(eventId, "Removed pending copyright claim."));
        takedown.IsSuccess.Should().BeTrue();

        Result add = await Sender.Send(new AddItemToCartCommand(customerId, ticketTypeId, 1m));
        add.Error.Should().Be(CartErrors.EventTakenDown);
    }
}
