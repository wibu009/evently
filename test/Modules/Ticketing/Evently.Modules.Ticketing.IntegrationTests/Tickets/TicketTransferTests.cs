using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Tickets.CreateTicketBatch;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.AcceptTicketTransfer;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.CloseTicketTransfer;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.GetMyTransfers;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.OfferTicketTransfer;
using Evently.Modules.Ticketing.Domain.Tickets;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Tickets;

public class TicketTransferTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string HolderEmail = "holder@evently.test";

    private async Task<(Guid HolderId, Ticket Ticket)> HeldTicketAsync(DateTime? startsAtUtc = null)
    {
        Guid holderId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, price: 15m, startsAtUtc: startsAtUtc ?? DateTime.UtcNow.AddDays(7));
        await Sender.Send(new AddItemToCartCommand(holderId, tier, 1m));
        Result<Guid> order = await Sender.Send(new CreateOrderCommand(holderId));
        await Sender.PayOrderAsync(PaymentSimulator, order.Value, holderId);
        await Sender.Send(new CreateTicketBatchCommand(order.Value)); // the saga issues them too; idempotent either way

        Ticket ticket = await DbContext.Set<Ticket>().AsNoTracking().FirstAsync(t => t.OrderId == order.Value);

        return (holderId, ticket);
    }

    private static string RecipientEmail() => $"friend-{Guid.NewGuid():N}@evently.test";

    private Task<Result<Guid>> OfferAsync(Guid ticketId, Guid holderId, string recipient) =>
        Sender.Send(new OfferTicketTransferCommand(ticketId, holderId, HolderEmail, recipient, "Enjoy the show!"));

    [Fact]
    public async Task TheTicketMoves_OnlyWhenTheRecipientAccepts_AndGetsANewCode()
    {
        (Guid holderId, Ticket ticket) = await HeldTicketAsync();
        Guid recipientId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        string recipient = RecipientEmail();

        Result<Guid> offer = await OfferAsync(ticket.Id, holderId, recipient);
        offer.IsSuccess.Should().BeTrue();

        // Offered, not moved: still the holder's, same code.
        Ticket stillHeld = await DbContext.Set<Ticket>().AsNoTracking().SingleAsync(t => t.Id == ticket.Id);
        stillHeld.CustomerId.Should().Be(holderId);
        stillHeld.Code.Should().Be(ticket.Code);

        Result accept = await Sender.Send(new AcceptTicketTransferCommand(offer.Value, recipientId, recipient.ToUpperInvariant()));
        accept.IsSuccess.Should().BeTrue();

        Ticket moved = await DbContext.Set<Ticket>().AsNoTracking().SingleAsync(t => t.Id == ticket.Id);
        moved.CustomerId.Should().Be(recipientId);
        moved.Code.Should().NotBe(ticket.Code);

        Result<IReadOnlyList<TicketTransferResponse>> mine = await Sender.Send(new GetMyTransfersQuery(holderId, HolderEmail));
        mine.Value.Should().ContainSingle(t => t.Id == offer.Value && t.Status == "Accepted" && t.Direction == "Outgoing");
    }

    [Fact]
    public async Task OnlyTheAddressedVerifiedEmail_CanAccept()
    {
        (Guid holderId, Ticket ticket) = await HeldTicketAsync();
        Guid thiefId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Result<Guid> offer = await OfferAsync(ticket.Id, holderId, RecipientEmail());

        Result wrongEmail = await Sender.Send(new AcceptTicketTransferCommand(offer.Value, thiefId, "thief@evently.test"));
        Result unverified = await Sender.Send(new AcceptTicketTransferCommand(offer.Value, thiefId, null));

        wrongEmail.Error.Should().Be(TicketTransferErrors.NotFound);
        unverified.Error.Should().Be(TicketTransferErrors.EmailNotVerified);
    }

    [Fact]
    public async Task OnlyTheHolder_CanOffer_AndNeedsAVerifiedEmail()
    {
        (Guid holderId, Ticket ticket) = await HeldTicketAsync();
        Guid strangerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        Result<Guid> stranger = await Sender.Send(new OfferTicketTransferCommand(ticket.Id, strangerId, "s@evently.test", RecipientEmail(), null));
        Result<Guid> unverified = await Sender.Send(new OfferTicketTransferCommand(ticket.Id, holderId, null, RecipientEmail(), null));

        stranger.Error.Should().Be(TicketErrors.NotFound(ticket.Id));
        unverified.Error.Should().Be(TicketTransferErrors.EmailNotVerified);
    }

    [Fact]
    public async Task OneOpenOfferPerTicket_UntilTheHolderCancels()
    {
        (Guid holderId, Ticket ticket) = await HeldTicketAsync();
        Result<Guid> first = await OfferAsync(ticket.Id, holderId, RecipientEmail());

        Result<Guid> second = await OfferAsync(ticket.Id, holderId, RecipientEmail());
        second.Error.Should().Be(TicketTransferErrors.AlreadyPending);

        (await Sender.Send(new CloseTicketTransferCommand(first.Value, holderId, HolderEmail, CloseTransferAction.Cancel))).IsSuccess.Should().BeTrue();

        Result<Guid> again = await OfferAsync(ticket.Id, holderId, RecipientEmail());
        again.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task ACanceledOrDeclinedOffer_CannotBeAcceptedAnyMore()
    {
        (Guid holderId, Ticket ticket) = await HeldTicketAsync();
        Guid recipientId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        string recipient = RecipientEmail();
        Result<Guid> offer = await OfferAsync(ticket.Id, holderId, recipient);

        (await Sender.Send(new CloseTicketTransferCommand(offer.Value, recipientId, recipient, CloseTransferAction.Decline))).IsSuccess.Should().BeTrue();

        Result accept = await Sender.Send(new AcceptTicketTransferCommand(offer.Value, recipientId, recipient));
        accept.Error.Should().Be(TicketTransferErrors.NoLongerOpen);
    }

    [Fact]
    public async Task Transfers_CloseShortlyBeforeTheEvent()
    {
        (Guid holderId, Ticket ticket) = await HeldTicketAsync(startsAtUtc: DateTime.UtcNow.AddMinutes(30));

        Result<Guid> offer = await OfferAsync(ticket.Id, holderId, RecipientEmail());

        offer.Error.Should().Be(TicketTransferErrors.Locked);
    }

    [Fact]
    public async Task AnOfferNeverOutlivesTheLock()
    {
        DateTime startsAt = DateTime.UtcNow.AddHours(5);
        (Guid holderId, Ticket ticket) = await HeldTicketAsync(startsAt);

        Result<Guid> offer = await OfferAsync(ticket.Id, holderId, RecipientEmail());

        TicketTransfer transfer = await DbContext.Set<TicketTransfer>().AsNoTracking().SingleAsync(t => t.Id == offer.Value);
        transfer.ExpiresAtUtc.Should().BeCloseTo(startsAt.AddHours(-2), TimeSpan.FromSeconds(5));
    }
}
