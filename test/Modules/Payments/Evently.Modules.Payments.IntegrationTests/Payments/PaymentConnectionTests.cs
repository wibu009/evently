using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Application.Payments.Connections;
using Evently.Modules.Payments.Application.Payments.ReconcilePayment;
using Evently.Modules.Payments.Application.Payments.StartPayment;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Payments.IntegrationTests.Payments;

public class PaymentConnectionTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly GatewayCredentialsInput FakeCreds = new(
        SecretKey: null,
        PublishableKey: null,
        WebhookSecret: "whsec_test_1",
        ConnectedAccountId: null,
        ClientId: null,
        ApiKey: "fake_merchanta_123456",
        ChecksumKey: null,
        TerminalCode: null);

    private Task<Result<PaymentConnectionResponse>> ConnectAsync(Guid organizationId, GatewayCredentialsInput credentials) =>
        Sender.Send(new CreatePaymentConnectionCommand(
            CommandHelpers.ActorId, organizationId, PaymentConnectionProvider.Fake, PaymentConnectionMode.Test, "Gateway", ["USD"], credentials));

    [Theory]
    [InlineData("BTC")]
    [InlineData("RUB")]
    public async Task AGateway_CannotClaimACurrencyEventlyDoesNotSellIn(string currency)
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId);
        await Sender.SetSellerAsync(orgId);

        Result<PaymentConnectionResponse> result = await Sender.Send(new CreatePaymentConnectionCommand(
            CommandHelpers.ActorId, orgId, PaymentConnectionProvider.Fake, PaymentConnectionMode.Test, "Gateway", ["USD", currency], FakeCreds));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
        (await DbContext.PaymentConnections.AnyAsync(c => c.OrganizationId == orgId)).Should().BeFalse();
    }

    [Fact]
    public async Task AStripeAccount_TakesEveryCurrencyExceptDong()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId);
        await Sender.SetSellerAsync(orgId);

        (await Sender.Send(new StartStripeConnectCommand(CommandHelpers.ActorId, orgId))).IsSuccess.Should().BeTrue();

        PaymentConnection connection = await DbContext.PaymentConnections.AsNoTracking().SingleAsync(c => c.OrganizationId == orgId);
        connection.SupportedCurrencies.Split(',').Should().BeEquivalentTo(
            Currencies.All.Select(c => c.Code).Where(code => code != "VND"));
    }

    [Fact]
    public async Task PaymentConnection_ShouldDryRunVerify_RotateWithOverlap_AndRejectInvalidCredentials()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId);
        await Sender.SetSellerAsync(orgId);

        Result<PaymentConnectionResponse> invalid = await ConnectAsync(orgId, FakeCreds with { ApiKey = "invalid_secret" });

        invalid.IsFailure.Should().BeTrue();
        invalid.Error.Should().Be(PaymentConnectionErrors.VerificationFailed("API key was rejected by the gateway dry-run check."));

        Result<PaymentConnectionResponse> created = await ConnectAsync(orgId, FakeCreds);
        created.IsSuccess.Should().BeTrue();
        created.Value.Status.Should().Be(nameof(PaymentConnectionStatus.Active));
        created.Value.KeyVersion.Should().Be(1);
        created.Value.WebhookUrl.Should().Contain(created.Value.Id.ToString());

        Result<PaymentConnectionResponse> rotated = await Sender.Send(new RotatePaymentConnectionCommand(
            CommandHelpers.ActorId,
            orgId,
            created.Value.Id,
            FakeCreds with { ApiKey = "fake_merchanta_789012", WebhookSecret = "whsec_test_2" }));

        rotated.IsSuccess.Should().BeTrue();
        rotated.Value.KeyVersion.Should().Be(2);

        PaymentConnection stored = await DbContext.Set<PaymentConnection>()
            .AsNoTracking()
            .SingleAsync(c => c.Id == created.Value.Id);
        stored.PreviousWebhookSecretEncrypted.Should().NotBeNullOrWhiteSpace();
        stored.PreviousWebhookSecretExpiresAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task DisablingAndReconnecting_DoesNotSkipTheCooldown_WhileEventsAreOnSale()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.SeedPublishedEventAsync(organizationId, DateTime.UtcNow.AddDays(10));

        Result<PaymentConnectionResponse> first = await ConnectAsync(organizationId, FakeCreds);
        first.IsSuccess.Should().BeTrue();
        (await Sender.Send(new DisablePaymentConnectionCommand(CommandHelpers.ActorId, organizationId, first.Value.Id))).IsSuccess.Should().BeTrue();

        Result<PaymentConnectionResponse> second = await ConnectAsync(organizationId, FakeCreds with { ApiKey = "fake_attacker_999999" });

        second.Error.Should().Be(PaymentConnectionErrors.CooldownActive);
    }

    [Fact]
    public async Task Rotation_KeepsTheSameMerchant_AndRefusesAnotherAccount()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        Result<PaymentConnectionResponse> connection = await ConnectAsync(organizationId, FakeCreds);

        Result<PaymentConnectionResponse> sameMerchant = await Sender.Send(new RotatePaymentConnectionCommand(
            CommandHelpers.ActorId, organizationId, connection.Value.Id, FakeCreds with { ApiKey = "fake_merchanta_777777" }));
        Result<PaymentConnectionResponse> otherMerchant = await Sender.Send(new RotatePaymentConnectionCommand(
            CommandHelpers.ActorId, organizationId, connection.Value.Id, FakeCreds with { ApiKey = "fake_merchantb_777777" }));

        sameMerchant.IsSuccess.Should().BeTrue();
        otherMerchant.Error.Should().Be(PaymentConnectionErrors.MerchantChanged);
    }

    [Fact]
    public async Task Webhooks_OnlyReachPaymentsOfTheirOwnConnection()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        (Guid orderId, Guid fan, _) = await Sender.CreatePendingPaymentAsync(20m, organizationId: orgId);
        await Sender.PayOrderAsync(PaymentSimulator, orderId, fan);
        string reference = (await DbContext.Set<Payment>().AsNoTracking().SingleAsync(p => p.OrderId == orderId)).TransactionReference!;

        Result<PaymentStatusResponse> foreign = await Sender.Send(
            new ReconcilePaymentCommand(TransactionReference: reference, PaymentConnectionId: Guid.CreateVersion7()));
        Result<PaymentStatusResponse> platform = await Sender.Send(new ReconcilePaymentCommand(TransactionReference: reference));

        foreign.Error.Should().Be(PaymentErrors.NotFoundByReference);
        platform.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task ConnectingStripe_GoesLive_AfterOnboarding_WithoutStoringSecrets()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);

        Result<StripeConnectLinkResponse> link = await Sender.Send(new StartStripeConnectCommand(CommandHelpers.ActorId, organizationId));
        link.IsSuccess.Should().BeTrue();

        Result<PaymentConnectionResponse> refreshed = await Sender.Send(
            new RefreshStripeConnectCommand(CommandHelpers.ActorId, organizationId, link.Value.ConnectionId));
        refreshed.IsSuccess.Should().BeTrue();

        Result<StripeConnectLinkResponse> again = await Sender.Send(new StartStripeConnectCommand(CommandHelpers.ActorId, organizationId));

        refreshed.Value.Status.Should().Be(nameof(PaymentConnectionStatus.Active));
        refreshed.Value.Provider.Should().Be("stripe-connect");
        refreshed.Value.ExternalAccountId.Should().StartWith("acct_");
        refreshed.Value.PayoutDestination.Should().NotBeNullOrWhiteSpace();
        again.Error.Should().Be(PaymentConnectionErrors.DuplicateActiveConnection);

        PaymentConnection stored = await DbContext.Set<PaymentConnection>().AsNoTracking().SingleAsync(c => c.Id == refreshed.Value.Id);
        stored.KeyHint.Should().NotContain("sk_");
    }

    [Fact]
    public async Task AnAccountConnectedLongAgo_LearnsTheNewCurrencies()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        Guid connectionId = (await Sender.Send(new StartStripeConnectCommand(CommandHelpers.ActorId, organizationId))).Value.ConnectionId;
        await Sender.Send(new RefreshStripeConnectCommand(CommandHelpers.ActorId, organizationId, connectionId));
        await DbContext.PaymentConnections.Where(c => c.Id == connectionId).ExecuteUpdateAsync(c => c.SetProperty(x => x.SupportedCurrencies, "USD"));
        DbContext.ChangeTracker.Clear();

        (await Sender.Send(new RefreshStripeConnectCommand(CommandHelpers.ActorId, organizationId, connectionId))).IsSuccess.Should().BeTrue();

        PaymentConnection stored = await DbContext.PaymentConnections.AsNoTracking().SingleAsync(c => c.Id == connectionId);
        stored.Status.Should().Be(PaymentConnectionStatus.Active);
        stored.SupportsCurrency("EUR").Should().BeTrue();
        stored.SupportsCurrency("VND").Should().BeFalse();
    }

    [Fact]
    public async Task KeyBasedGateways_GetTheirWebhookRegistered_AndShowWhereMoneyLands()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);

        Result<PaymentConnectionResponse> connection = await ConnectAsync(organizationId, FakeCreds);
        Result<IReadOnlyList<PaymentConnectionResponse>> listed = await Sender.Send(
            new GetOrganizationPaymentConnectionsQuery(CommandHelpers.ActorId, organizationId));

        connection.IsSuccess.Should().BeTrue();
        listed.Value.Single().WebhookAutoRegistered.Should().BeTrue();
        listed.Value.Single().PayoutDestination.Should().Contain("****");
    }

    private async Task<Guid> SellOneTicketAsync(Guid organizationId)
    {
        (Guid orderId, Guid fan, _) = await Sender.CreatePendingPaymentAsync(20m, organizationId: organizationId);
        await Sender.PayOrderAsync(PaymentSimulator, orderId, fan);

        return orderId;
    }

    private async Task<Guid?> ConnectionUsedForANewOrderAsync(Guid organizationId)
    {
        (Guid orderId, _, _) = await Sender.CreatePendingPaymentAsync(20m, organizationId: organizationId);

        return (await DbContext.Set<Payment>().AsNoTracking().SingleAsync(p => p.OrderId == orderId)).PaymentConnectionId;
    }

    /// <summary>The clock of the host is real: the past is written straight into the table.</summary>
    private Task<int> LiveSinceDaysAsync(Guid connectionId, int days) =>
        DbContext.Database.ExecuteSqlAsync(
            $"""
            UPDATE payments.payment_connections
            SET active_from_utc = active_from_utc - make_interval(days => {days}),
                cooldown_until_utc = NULL
            WHERE id = {connectionId}
            """);

    [Fact]
    public async Task FirstGateway_OfANewOrganization_WorksAtOnce()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);

        Result<PaymentConnectionResponse> first = await ConnectAsync(organizationId, FakeCreds);

        first.Value.ActiveFromUtc.Should().BeOnOrBefore(DateTime.UtcNow);
        (await ConnectionUsedForANewOrderAsync(organizationId)).Should().Be(first.Value.Id);
    }

    [Fact]
    public async Task GatewayOfAnotherAccount_Waits_WhileTheCurrentOneKeepsTakingTheMoney()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        Result<PaymentConnectionResponse> current = await ConnectAsync(organizationId, FakeCreds);
        await LiveSinceDaysAsync(current.Value.Id, 10);

        Result<PaymentConnectionResponse> replacement = await ConnectAsync(organizationId, FakeCreds with { ApiKey = "fake_thief_999999" });
        Guid? before = await ConnectionUsedForANewOrderAsync(organizationId);

        // Checking the keys again must not shorten the wait.
        (await Sender.Send(new VerifyPaymentConnectionCommand(CommandHelpers.ActorId, organizationId, replacement.Value.Id)))
            .IsSuccess.Should().BeTrue();
        Guid? afterVerify = await ConnectionUsedForANewOrderAsync(organizationId);
        Result<PaymentConnectionResponse> third = await ConnectAsync(organizationId, FakeCreds with { ApiKey = "fake_thirdone_999999" });

        await LiveSinceDaysAsync(replacement.Value.Id, 2);
        Guid? later = await ConnectionUsedForANewOrderAsync(organizationId);

        // Nor does checking the old gateway take the money back.
        await Sender.Send(new VerifyPaymentConnectionCommand(CommandHelpers.ActorId, organizationId, current.Value.Id));
        Guid? afterOldVerify = await ConnectionUsedForANewOrderAsync(organizationId);

        replacement.IsSuccess.Should().BeTrue();
        replacement.Value.ActiveFromUtc.Should().BeCloseTo(DateTime.UtcNow.AddHours(24), TimeSpan.FromMinutes(5));
        before.Should().Be(current.Value.Id);
        afterVerify.Should().Be(current.Value.Id);
        third.Error.Should().Be(PaymentConnectionErrors.ReplacementAlreadyWaiting);
        later.Should().Be(replacement.Value.Id);
        afterOldVerify.Should().Be(replacement.Value.Id);
    }

    [Fact]
    public async Task CancelledGateway_NeverTakesOver_AndCannotBeSwitchedBackOn()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        Result<PaymentConnectionResponse> current = await ConnectAsync(organizationId, FakeCreds);
        await LiveSinceDaysAsync(current.Value.Id, 10);
        GatewayCredentialsInput thief = FakeCreds with { ApiKey = "fake_thief_999999" };
        Result<PaymentConnectionResponse> replacement = await ConnectAsync(organizationId, thief);

        Result cancelled = await Sender.Send(new DisablePaymentConnectionCommand(CommandHelpers.ActorId, organizationId, replacement.Value.Id));
        Result<PaymentConnectionResponse> verified = await Sender.Send(
            new VerifyPaymentConnectionCommand(CommandHelpers.ActorId, organizationId, replacement.Value.Id));
        await LiveSinceDaysAsync(replacement.Value.Id, 2);
        Guid? used = await ConnectionUsedForANewOrderAsync(organizationId);

        cancelled.IsSuccess.Should().BeTrue();
        verified.Error.Should().Be(PaymentConnectionErrors.AlreadyDisabled);
        used.Should().Be(current.Value.Id);
    }

    [Fact]
    public async Task ACancelledNewcomer_IsNotAKnownAccount_WhenItIsConnectedAgain()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        Result<PaymentConnectionResponse> current = await ConnectAsync(organizationId, FakeCreds);
        await LiveSinceDaysAsync(current.Value.Id, 10);
        GatewayCredentialsInput thief = FakeCreds with { ApiKey = "fake_thief_999999" };
        Result<PaymentConnectionResponse> replacement = await ConnectAsync(organizationId, thief);
        await Sender.Send(new DisablePaymentConnectionCommand(CommandHelpers.ActorId, organizationId, replacement.Value.Id));

        Result<PaymentConnectionResponse> again = await ConnectAsync(organizationId, thief);

        again.Value.ActiveFromUtc.Should().BeAfter(DateTime.UtcNow.AddHours(23));
    }

    [Fact]
    public async Task ReconnectingTheSameAccount_WorksAtOnce()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.SeedPublishedEventAsync(organizationId, DateTime.UtcNow.AddDays(10));
        Result<PaymentConnectionResponse> current = await ConnectAsync(organizationId, FakeCreds);
        await Sender.Send(new DisablePaymentConnectionCommand(CommandHelpers.ActorId, organizationId, current.Value.Id));

        Result<PaymentConnectionResponse> again = await ConnectAsync(organizationId, FakeCreds with { ApiKey = "fake_merchanta_555555" });

        again.IsSuccess.Should().BeTrue();
        again.Value.ActiveFromUtc.Should().BeOnOrBefore(DateTime.UtcNow);
    }

    [Fact]
    public async Task FirstGateway_Waits_WhenTheOrganizationAlreadySoldTickets()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        await SellOneTicketAsync(organizationId);

        Result<PaymentConnectionResponse> first = await ConnectAsync(organizationId, FakeCreds);
        Result<StripeConnectLinkResponse> stripe = await Sender.Send(new StartStripeConnectCommand(CommandHelpers.ActorId, organizationId));

        first.Value.ActiveFromUtc.Should().BeAfter(DateTime.UtcNow.AddHours(23));
        stripe.Error.Should().Be(PaymentConnectionErrors.ReplacementAlreadyWaiting);
    }

    [Fact]
    public async Task ConnectingStripe_Waits_WhenAnotherGatewayIsInUse()
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        Result<PaymentConnectionResponse> current = await ConnectAsync(organizationId, FakeCreds);
        await LiveSinceDaysAsync(current.Value.Id, 10);

        Result<StripeConnectLinkResponse> link = await Sender.Send(new StartStripeConnectCommand(CommandHelpers.ActorId, organizationId));
        Result<PaymentConnectionResponse> refreshed = await Sender.Send(
            new RefreshStripeConnectCommand(CommandHelpers.ActorId, organizationId, link.Value.ConnectionId));

        refreshed.Value.ActiveFromUtc.Should().BeAfter(DateTime.UtcNow.AddHours(23));
        (await ConnectionUsedForANewOrderAsync(organizationId)).Should().Be(current.Value.Id);
    }
}
