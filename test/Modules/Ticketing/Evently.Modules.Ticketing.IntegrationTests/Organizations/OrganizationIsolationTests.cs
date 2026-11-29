using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Organizations.ApplyStatusChange;
using Evently.Modules.Ticketing.Application.Organizations.GetAuditLog;
using Evently.Common.Application.Auditing;
using Evently.Modules.Ticketing.Application.Payments.RefundPayment;
using Evently.Modules.Ticketing.Application.PromoCodes.CreatePromoCode;
using Evently.Modules.Ticketing.Application.PromoCodes.DeactivatePromoCode;
using Evently.Modules.Ticketing.Application.PromoCodes.GetPromoCodes;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.PromoCodes;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Organizations;

/// <summary>Organizers only see and act on their own promo codes, orders and payments.</summary>
public class OrganizationIsolationTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static CreatePromoCodeCommand PromoCode(Guid actorId, Guid organizationId, string code) =>
        new(actorId, organizationId, code, (int)DiscountType.Percentage, 10m, "USD", null, DateTime.UtcNow.AddDays(-1), null);

    [Fact]
    public async Task Should_DenyPromoCodeCreation_ForAnotherOrganization()
    {
        // Arrange
        var rival = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(rival, Guid.CreateVersion7());

        // Act
        Result<Guid> result = await Sender.Send(PromoCode(rival, CommandHelpers.OrganizationId, $"X{Guid.NewGuid():N}"[..12]));

        // Assert
        result.Error.Should().Be(OrganizationAccess.Denied);
    }

    [Fact]
    public async Task Should_DenyPromoCodeManagement_ToDoorStaff()
    {
        // Arrange
        var organizationId = Guid.CreateVersion7();
        var doorStaff = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(doorStaff, organizationId, OrganizationRole.DoorStaff);

        // Act
        Result<Guid> result = await Sender.Send(PromoCode(doorStaff, organizationId, "DOOR10"));

        // Assert
        result.Error.Should().Be(OrganizationAccess.Denied);
    }

    [Fact]
    public async Task Should_DenyDeactivation_OfAnotherOrganizationsPromoCode()
    {
        // Arrange
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, CommandHelpers.OrganizationId);
        Result<Guid> promo = await Sender.Send(PromoCode(CommandHelpers.ActorId, CommandHelpers.OrganizationId, $"D{Guid.NewGuid():N}"[..12]));
        promo.IsSuccess.Should().BeTrue();

        var rival = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(rival, Guid.CreateVersion7());

        // Act
        Result result = await Sender.Send(new DeactivatePromoCodeCommand(rival, promo.Value));

        // Assert
        result.Error.Should().Be(OrganizationAccess.Denied);
    }

    [Fact]
    public async Task Should_ListOnlyOwnPromoCodes_AndAllowSameCodeAcrossOrganizations()
    {
        // Arrange
        await CleanDatabaseAsync();

        var otherOrganization = Guid.CreateVersion7();
        var otherOwner = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, CommandHelpers.OrganizationId);
        await Sender.JoinOrganizationAsync(otherOwner, otherOrganization);

        (await Sender.Send(PromoCode(CommandHelpers.ActorId, CommandHelpers.OrganizationId, "EARLYBIRD"))).IsSuccess.Should().BeTrue();
        (await Sender.Send(PromoCode(otherOwner, otherOrganization, "EARLYBIRD"))).IsSuccess.Should().BeTrue();

        // Act
        Result<GetPromoCodesResponse> mine = await Sender.Send(new GetPromoCodesQuery(CommandHelpers.ActorId, CommandHelpers.OrganizationId, 1, 50));

        // Assert
        mine.Value.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task Should_RejectCart_MixingTwoOrganizers()
    {
        // Arrange
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var firstTier = Guid.CreateVersion7();
        var secondTier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), firstTier, 5m);
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), secondTier, 5m, Guid.CreateVersion7());

        (await Sender.Send(new AddItemToCartCommand(customerId, firstTier, 1m))).IsSuccess.Should().BeTrue();

        // Act
        Result result = await Sender.Send(new AddItemToCartCommand(customerId, secondTier, 1m));

        // Assert
        result.Error.Should().Be(CartErrors.DifferentOrganizer);
    }

    [Fact]
    public async Task Should_IgnorePromoCode_OfAnotherOrganizer_AtCheckout()
    {
        // Arrange — the rival organizer runs a 100% code; it must not apply to our tickets
        var rivalOrganization = Guid.CreateVersion7();
        var rivalOwner = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(rivalOwner, rivalOrganization);
        string code = $"R{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        (await Sender.Send(PromoCode(rivalOwner, rivalOrganization, code))).IsSuccess.Should().BeTrue();

        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 5m);
        await Sender.Send(new AddItemToCartCommand(customerId, tier, 1m));

        // Act
        Result<Guid> result = await Sender.Send(new CreateOrderCommand(customerId, code));

        // Assert
        result.Error.Should().Be(PromoCodeErrors.NotFoundByCode(code));
    }

    [Fact]
    public async Task Should_DenyRefund_OfAnotherOrganizationsPayment()
    {
        // Arrange
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 5m);
        await Sender.Send(new AddItemToCartCommand(customerId, tier, 1m));
        Result<Guid> order = await Sender.Send(new CreateOrderCommand(customerId));

        Guid paymentId = await DbContext.Set<Payment>()
            .Where(p => p.OrderId == order.Value)
            .Select(p => p.Id)
            .SingleAsync(CancellationToken.None);

        var rival = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(rival, Guid.CreateVersion7(), OrganizationRole.Finance);

        // Act
        Result result = await Sender.Send(new RefundPaymentCommand(rival, paymentId, null));

        // Assert
        result.Error.Should().Be(OrganizationAccess.Denied);
    }

    [Fact]
    public async Task Should_StopSales_WhileTheOrganizerIsSuspended()
    {
        // Arrange — a ticket already sits in the cart when staff suspend the organizer
        var organizationId = Guid.CreateVersion7();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var tier = Guid.CreateVersion7();
        var otherTier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 5m, organizationId);
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), otherTier, 5m, organizationId);
        (await Sender.Send(new AddItemToCartCommand(customerId, tier, 1m))).IsSuccess.Should().BeTrue();

        await Sender.Send(new ApplyOrganizationStatusChangeCommand(organizationId, OrganizationStatus.Suspended, DateTime.UtcNow));

        // Act
        Result addMore = await Sender.Send(new AddItemToCartCommand(customerId, otherTier, 1m));
        Result<Guid> checkout = await Sender.Send(new CreateOrderCommand(customerId));

        // Assert
        addMore.Error.Should().Be(CartErrors.OrganizerSuspended);
        checkout.Error.Should().Be(CartErrors.OrganizerSuspended);
    }

    [Fact]
    public async Task Should_IgnoreStaleStatusMessages()
    {
        var organizationId = Guid.CreateVersion7();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 5m, organizationId);
        DateTime now = DateTime.UtcNow;

        await Sender.Send(new ApplyOrganizationStatusChangeCommand(organizationId, OrganizationStatus.Unverified, now));
        // the older "suspended" message is redelivered after the reinstatement
        await Sender.Send(new ApplyOrganizationStatusChangeCommand(organizationId, OrganizationStatus.Suspended, now.AddMinutes(-1)));

        (await Sender.Send(new AddItemToCartCommand(customerId, tier, 1m))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Should_AuditPromoCodeActions_AndForeignAttempts()
    {
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, CommandHelpers.OrganizationId);
        Result<Guid> promo = await Sender.Send(PromoCode(CommandHelpers.ActorId, CommandHelpers.OrganizationId, $"A{Guid.NewGuid():N}"[..12]));
        var rival = Guid.CreateVersion7();
        await Sender.Send(new DeactivatePromoCodeCommand(rival, promo.Value));

        Result<IReadOnlyList<AuditEntryResponse>> log = await Sender.Send(new GetOrganizationAuditLogQuery(CommandHelpers.ActorId, CommandHelpers.OrganizationId));

        log.Value.Should().Contain(e => e.Action == "CreatePromoCode" && e.Outcome == "Succeeded");
        log.Value.Should().Contain(e => e.Action == "DeactivatePromoCode" && e.Outcome == "Denied" && e.ActorId == rival);
    }
}
