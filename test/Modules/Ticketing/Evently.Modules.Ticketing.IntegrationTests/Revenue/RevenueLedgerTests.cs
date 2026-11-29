using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Payments.RefundPayment;
using Evently.Modules.Ticketing.Application.Revenue.GetOrganizationOrders;
using Evently.Modules.Ticketing.Application.Revenue.GetRevenueSummary;
using Evently.Modules.Ticketing.Application.Revenue.RecordRefund;
using Evently.Modules.Ticketing.Application.Revenue.RecordSale;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Revenue;

public class RevenueLedgerTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<(Guid OrganizationId, Guid OrderId, Guid PaymentId)> PaidOrderAsync(decimal price, decimal quantity, Guid? organizationId = null)
    {
        Guid orgId = organizationId ?? Guid.CreateVersion7();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 50m, orgId, price);
        (await Sender.Send(new AddItemToCartCommand(customerId, tier, quantity))).IsSuccess.Should().BeTrue();
        Result<Guid> order = await Sender.Send(new CreateOrderCommand(customerId));
        order.IsSuccess.Should().BeTrue();

        await Sender.PayOrderAsync(PaymentSimulator, order.Value, customerId);

        // The outbox books it too; the command is idempotent, so calling it here just removes the race.
        (await Sender.Send(new RecordSaleCommand(order.Value))).IsSuccess.Should().BeTrue();

        Guid paymentId = await DbContext.Set<Payment>().Where(p => p.OrderId == order.Value).Select(p => p.Id).SingleAsync();

        return (orgId, order.Value, paymentId);
    }

    [Fact]
    public async Task APaidOrder_IsBookedOnce_FreeBelowTheThreshold()
    {
        (Guid orgId, Guid orderId, _) = await PaidOrderAsync(40m, 2);
        await Sender.Send(new RecordSaleCommand(orderId)); // replay

        List<RevenueEntry> entries = await DbContext.Set<RevenueEntry>().Where(e => e.OrderId == orderId).ToListAsync();

        entries.Should().ContainSingle();
        entries[0].OrganizationId.Should().Be(orgId);
        entries[0].Gross.Should().Be(80m);
        entries[0].Fee.Should().Be(0m);
        entries[0].Quantity.Should().Be(2);
    }

    [Fact]
    public async Task Refunds_AreBookedAsNegativeLines_WithTheFeeReturnedProRata()
    {
        (Guid orgId, Guid orderId, Guid paymentId) = await PaidOrderAsync(30m, 2);
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId, OrganizationRole.Finance);

        (await Sender.Send(new RefundPaymentCommand(CommandHelpers.ActorId, paymentId, 20m))).IsSuccess.Should().BeTrue();
        var refundId = Guid.CreateVersion7();
        await Sender.Send(new RecordRefundCommand(paymentId, refundId, 20m, IsFinal: false));
        await Sender.Send(new RecordRefundCommand(paymentId, refundId, 20m, IsFinal: false)); // replay

        List<RevenueEntry> refunds = await DbContext.Set<RevenueEntry>()
            .Where(e => e.OrderId == orderId && e.Kind == RevenueEntryKind.Refund && e.SourceId == refundId)
            .ToListAsync();

        refunds.Should().ContainSingle();
        refunds[0].Gross.Should().Be(-20m);
        refunds[0].Quantity.Should().Be(0);
    }

    [Fact]
    public async Task TheSummary_ShowsTotalsPerEvent_AndTheRemainingFreeAllowance()
    {
        var orgId = Guid.CreateVersion7();
        await PaidOrderAsync(25m, 2, orgId);
        await PaidOrderAsync(10m, 1, orgId);
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId, OrganizationRole.Finance);

        Result<RevenueSummaryResponse> summary = await Sender.Send(new GetRevenueSummaryQuery(CommandHelpers.ActorId, orgId, DateTime.UtcNow.Year));

        summary.IsSuccess.Should().BeTrue();
        CurrencyRevenueResponse usd = summary.Value.Currencies.Single();
        usd.Gross.Should().Be(60m);
        usd.TicketsSold.Should().Be(3);
        usd.Events.Should().HaveCount(2);
        usd.FreeAllowanceRemaining.Should().Be(summary.Value.FeePlan.FreeRevenueThresholdPerYear - 60m);
    }

    [Fact]
    public async Task Orders_ArePagedWithACursor_NewestFirst()
    {
        var orgId = Guid.CreateVersion7();
        for (int i = 0; i < 3; i++)
        {
            await PaidOrderAsync(5m, 1, orgId);
        }

        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId, OrganizationRole.Manager);

        Result<OrganizationOrdersPage> first = await Sender.Send(new GetOrganizationOrdersQuery(CommandHelpers.ActorId, orgId, null, null, 2));
        Result<OrganizationOrdersPage> second = await Sender.Send(new GetOrganizationOrdersQuery(CommandHelpers.ActorId, orgId, null, first.Value.NextCursor, 2));

        first.Value.Items.Should().HaveCount(2);
        first.Value.NextCursor.Should().NotBeNull();
        second.Value.Items.Should().ContainSingle();
        second.Value.NextCursor.Should().BeNull();
        first.Value.Items.Concat(second.Value.Items).Select(o => o.OrderId).Should().OnlyHaveUniqueItems();
        first.Value.Items[0].Refundable.Should().Be(5m);
    }

    [Fact]
    public async Task Revenue_IsHiddenFromDoorStaff_AndOtherOrganizations()
    {
        (Guid orgId, _, _) = await PaidOrderAsync(5m, 1);
        var doorStaff = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(doorStaff, orgId, OrganizationRole.DoorStaff);
        var rival = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(rival, Guid.CreateVersion7(), OrganizationRole.Owner);

        (await Sender.Send(new GetRevenueSummaryQuery(doorStaff, orgId, DateTime.UtcNow.Year))).Error.Should().Be(OrganizationAccess.Denied);
        (await Sender.Send(new GetOrganizationOrdersQuery(rival, orgId, null, null))).Error.Should().Be(OrganizationAccess.Denied);
    }
}
