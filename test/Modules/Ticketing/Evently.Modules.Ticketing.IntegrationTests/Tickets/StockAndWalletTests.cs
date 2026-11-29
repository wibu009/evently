using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Events.GetAvailability;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Tickets.CreateTicketBatch;
using Evently.Modules.Ticketing.Application.Tickets.GetMyTickets;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.AcceptTicketTransfer;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.OfferTicketTransfer;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Ticketing.IntegrationTests.Tickets;

public class StockAndWalletTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Availability_ReportsLiveStock_NotCapacity()
    {
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var eventId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(eventId, tier, 10m, price: 12m);
        await Sender.Send(new AddItemToCartCommand(customerId, tier, 3m));
        (await Sender.Send(new CreateOrderCommand(customerId))).IsSuccess.Should().BeTrue();

        Result<EventAvailabilityResponse> availability = await Sender.Send(new GetEventAvailabilityQuery(eventId));

        TierAvailabilityResponse row = availability.Value.Tiers.Single();
        row.Capacity.Should().Be(10m);
        row.Available.Should().Be(7m);
        availability.Value.OnSale.Should().BeTrue();
    }

    [Fact]
    public async Task MyTickets_FollowTheHolder_AcrossTransfers()
    {
        Guid holderId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Guid friendId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, price: 12m, startsAtUtc: DateTime.UtcNow.AddDays(10));
        await Sender.Send(new AddItemToCartCommand(holderId, tier, 1m));
        Result<Guid> order = await Sender.Send(new CreateOrderCommand(holderId));
        await Sender.PayOrderAsync(PaymentSimulator, order.Value, holderId);
        await Sender.Send(new CreateTicketBatchCommand(order.Value));

        MyTicketResponse ticket = (await Sender.Send(new GetMyTicketsQuery(holderId))).Value.Single();
        Result<Guid> offer = await Sender.Send(new OfferTicketTransferCommand(ticket.Id, holderId, "holder@evently.test", "friend@evently.test", null));
        (await Sender.Send(new GetMyTicketsQuery(holderId))).Value.Single().TransferPending.Should().BeTrue();

        (await Sender.Send(new AcceptTicketTransferCommand(offer.Value, friendId, "friend@evently.test"))).IsSuccess.Should().BeTrue();

        (await Sender.Send(new GetMyTicketsQuery(holderId))).Value.Should().BeEmpty();
        MyTicketResponse received = (await Sender.Send(new GetMyTicketsQuery(friendId))).Value.Single();
        received.ReceivedByTransfer.Should().BeTrue();
        received.Code.Should().NotBe(ticket.Code);
    }
}
