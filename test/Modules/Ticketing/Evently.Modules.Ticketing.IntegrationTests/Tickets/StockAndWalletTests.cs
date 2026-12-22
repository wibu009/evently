using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Events.GetAvailability;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Tickets.CreateTicketBatch;
using Evently.Modules.Ticketing.Application.Tickets.GetMyTickets;
using Evently.Modules.Ticketing.Application.Tickets.GetTicket;
using Evently.Modules.Ticketing.Application.Tickets.GetTicketsForOrder;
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
        await PayOrderAsync(order.Value);
        await Sender.Send(new CreateTicketBatchCommand(order.Value));

        MyTicketResponse ticket = (await Sender.Send(new GetMyTicketsQuery(holderId))).Value.Single();
        // The show is ten days away, so the holder does not see a code yet: read it the way the module itself does.
        string? oldCode = (await Sender.Send(new GetTicketQuery(ticket.Id))).Value.Code;
        Result<Guid> offer = await Sender.Send(new OfferTicketTransferCommand(ticket.Id, holderId, "holder@evently.test", "friend@evently.test", null));
        (await Sender.Send(new GetMyTicketsQuery(holderId))).Value.Single().TransferPending.Should().BeTrue();

        (await Sender.Send(new AcceptTicketTransferCommand(offer.Value, friendId, "friend@evently.test"))).IsSuccess.Should().BeTrue();

        (await Sender.Send(new GetMyTicketsQuery(holderId))).Value.Should().BeEmpty();
        MyTicketResponse received = (await Sender.Send(new GetMyTicketsQuery(friendId))).Value.Single();
        received.ReceivedByTransfer.Should().BeTrue();
        string? newCode = (await Sender.Send(new GetTicketQuery(received.Id))).Value.Code;
        newCode.Should().NotBeNullOrEmpty();
        newCode.Should().NotBe(oldCode);
    }

    [Theory]
    [InlineData(23, true)]
    [InlineData(25, false)]
    public async Task TheCode_IsShownToTheHolder_OnlyShortlyBeforeTheStart(int hoursToStart, bool shown)
    {
        DateTime start = DateTime.UtcNow.AddHours(hoursToStart);
        Guid holderId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, price: 12m, startsAtUtc: start);
        await Sender.Send(new AddItemToCartCommand(holderId, tier, 1m));
        Result<Guid> order = await Sender.Send(new CreateOrderCommand(holderId));
        await PayOrderAsync(order.Value);
        await Sender.Send(new CreateTicketBatchCommand(order.Value));

        MyTicketResponse mine = (await Sender.Send(new GetMyTicketsQuery(holderId))).Value.Single();
        TicketResponse single = (await Sender.Send(new GetTicketQuery(mine.Id, holderId))).Value;
        TicketResponse ofOrder = (await Sender.Send(new GetTicketsForOrderQuery(order.Value, holderId))).Value.Single();
        TicketResponse forTheDoor = (await Sender.Send(new GetTicketQuery(mine.Id))).Value;

        string? expected = shown ? forTheDoor.Code : null;
        forTheDoor.Code.Should().NotBeNullOrEmpty();
        mine.Code.Should().Be(expected);
        single.Code.Should().Be(expected);
        ofOrder.Code.Should().Be(expected);
        mine.CodeVisibleFromUtc.Should().BeCloseTo(start.AddHours(-24), TimeSpan.FromSeconds(5));
        ofOrder.CodeVisibleFromUtc.Should().Be(mine.CodeVisibleFromUtc);
        single.CodeVisibleFromUtc.Should().Be(mine.CodeVisibleFromUtc);
    }
}
