using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using Evently.Modules.Ticketing.Application.Revenue.RecordSale;
using Evently.Modules.Ticketing.Application.Tickets.CreateTicketBatch;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Refunds;

/// <summary>An order that was paid for and whose tickets were issued: where every refund starts.</summary>
internal sealed record Purchase(Guid OrganizationId, Guid EventId, Guid TierId, Guid BuyerId, Guid OrderId, IReadOnlyList<Guid> TicketIds);

#pragma warning disable CA1515
public abstract class RefundScenario(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
#pragma warning restore CA1515
{
    private protected const decimal Stock = 10m;

    private protected static DateTime InDays(double days) => DateTime.UtcNow.AddDays(days);

    private protected async Task<Purchase> BuyAsync(
        decimal price = 20m,
        decimal quantity = 2m,
        RefundPolicy policy = RefundPolicy.SevenDays,
        double startsInDays = 30,
        string currency = "USD",
        string? promoCode = null,
        Guid? organizationId = null,
        bool issueTickets = true)
    {
        Guid seller = organizationId ?? Guid.CreateVersion7();
        Guid eventId = Guid.CreateVersion7(), tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(
            eventId, tier, Stock, seller, price, InDays(startsInDays), currency, policy);
        Guid buyer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        Guid orderId = await OrderAsync(buyer, promoCode, issueTickets, (tier, quantity));

        return new Purchase(seller, eventId, tier, buyer, orderId, await TicketsOfAsync(orderId));
    }

    private protected async Task<Guid> OrderAsync(Guid buyer, string? promoCode, bool issueTickets, params (Guid Tier, decimal Quantity)[] items)
    {
        foreach ((Guid tier, decimal quantity) in items)
        {
            (await Sender.Send(new AddItemToCartCommand(buyer, tier, quantity))).IsSuccess.Should().BeTrue();
        }

        Result<Guid> order = await Sender.Send(new CreateOrderCommand(buyer, promoCode));
        order.IsSuccess.Should().BeTrue();
        await PayOrderAsync(order.Value);
        (await Sender.Send(new RecordSaleCommand(order.Value))).IsSuccess.Should().BeTrue();
        if (issueTickets)
        {
            (await Sender.Send(new CreateTicketBatchCommand(order.Value))).IsSuccess.Should().BeTrue();
        }

        return order.Value;
    }

    private protected Task<Result<RefundResponse>> AskAsync(Purchase purchase, IReadOnlyCollection<Guid>? tickets = null, string? reason = null) =>
        Sender.Send(new RequestRefundCommand(purchase.OrderId, purchase.BuyerId, tickets, reason));

    /// <summary>What Payments answers once the gateway took a refund (or could not).</summary>
    private protected async Task PaymentsReportsAsync(Guid orderId, Guid refundId, decimal amount, bool sellerMustPay = false, RefundSource source = RefundSource.Evently)
    {
        OrderPaymentReplica payment = await PaymentAsync(orderId);
        decimal total = (payment.AmountRefunded ?? 0m) + amount;
        (await Sender.Send(new ApplyPaymentRefundedCommand(
            payment.Id, orderId, refundId, amount, total, total == payment.Amount, DateTime.UtcNow, sellerMustPay, source))).IsSuccess.Should().BeTrue();
    }

    private protected Task<OrderPaymentReplica> PaymentAsync(Guid orderId) =>
        DbContext.Set<OrderPaymentReplica>().AsNoTracking().SingleAsync(p => p.OrderId == orderId);

    private protected Task<Order> OrderAsync(Guid orderId) => DbContext.Set<Order>().AsNoTracking().SingleAsync(o => o.Id == orderId);

    private protected Task<List<OrderRefund>> RefundsOfAsync(Guid orderId) =>
        DbContext.Set<OrderRefund>().AsNoTracking().Include(r => r.Tickets).Where(r => r.OrderId == orderId).OrderBy(r => r.Id).ToListAsync();

    private protected async Task<IReadOnlyList<Guid>> TicketsOfAsync(Guid orderId, bool archived = false) =>
        await DbContext.Set<Ticket>().AsNoTracking().Where(t => t.OrderId == orderId && t.Archived == archived).OrderBy(t => t.Id).Select(t => t.Id).ToListAsync();

    private protected async Task<decimal> AvailableAsync(Guid tierId) =>
        (await DbContext.Set<TicketType>().AsNoTracking().SingleAsync(t => t.Id == tierId)).AvailableQuantity;

    /// <summary>Lets time pass: nothing on the way there can be bought or rescheduled into the past.</summary>
    private protected async Task StartAtAsync(Guid eventId, double daysFromNow)
    {
        DateTime start = InDays(daysFromNow);
        await DbContext.Set<Event>().Where(e => e.Id == eventId).ExecuteUpdateAsync(e => e.SetProperty(x => x.StartAtUtc, start));
        DbContext.ChangeTracker.Clear();
    }

    private protected decimal SentToPayments(Guid orderId) => FakePayments.GetByOrderId(orderId)?.Refunds.Values.Sum() ?? 0m;
}
