using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Application.Refunds.AnswerRefundRequest;
using Evently.Modules.Ticketing.Application.Refunds.GetOrderRefunds;
using Evently.Modules.Ticketing.Application.Refunds.GetRefundRequests;
using Evently.Modules.Ticketing.Application.Refunds.Notifications;
using Evently.Modules.Ticketing.Application.Refunds.RefundTickets;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using Evently.Modules.Ticketing.Application.Tickets.MarkTicketUsed;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Ticketing.IntegrationTests.Refunds;

/// <summary>The organizer answers requests and gives money back on their own.</summary>
public class OrganizerRefundTests(IntegrationTestWebAppFactory factory) : RefundScenario(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    private async Task<(Purchase Purchase, Guid RequestId)> AskedAsync(decimal quantity = 2m)
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: quantity, policy: RefundPolicy.OnRequest);
        Result<RefundResponse> asked = await AskAsync(purchase, reason: "I'm ill");
        asked.Value.Status.Should().Be(nameof(OrderRefundStatus.Requested));

        return (purchase, asked.Value.Id);
    }

    private Task<Result<RefundResponse>> ApproveAsync(Purchase purchase, Guid requestId, Guid? actorId = null) =>
        Sender.Send(new ApproveRefundRequestCommand(actorId ?? CommandHelpers.ActorId, purchase.OrganizationId, requestId, "Get well soon"));

    private Task<Result> DeclineAsync(Purchase purchase, Guid requestId, string note = "Sold out, we can't resell it") =>
        Sender.Send(new DeclineRefundRequestCommand(CommandHelpers.ActorId, purchase.OrganizationId, requestId, note));

    [Fact]
    public async Task AnApprovedRequest_PaysTheBuyer_UnderTheSameRefundId()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync();

        Result<RefundResponse> approved = await ApproveAsync(purchase, requestId);

        approved.Value.Should().BeEquivalentTo(new { Id = requestId, Status = nameof(OrderRefundStatus.Processing), Amount = 40m });
        FakePayments.GetByOrderId(purchase.OrderId)!.Refunds.Should().ContainKey(requestId).WhoseValue.Should().Be(40m);
        (await OrderAsync(purchase.OrderId)).Status.Should().Be(OrderStatus.Refunded);

        // Nobody answers twice.
        (await ApproveAsync(purchase, requestId)).Error.Should().Be(OrderRefundErrors.AlreadyAnswered);
        (await DeclineAsync(purchase, requestId)).Error.Should().Be(OrderRefundErrors.AlreadyAnswered);
        SentToPayments(purchase.OrderId).Should().Be(40m);
    }

    [Fact]
    public async Task ApprovingAndDecliningAtOnce_HasOneOutcome()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync();

        Result[] results = await Task.WhenAll(Enumerable.Range(0, 6).Select(async i =>
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();
            Result answer = i % 2 == 0
                ? await sender.Send(new ApproveRefundRequestCommand(CommandHelpers.ActorId, purchase.OrganizationId, requestId, null))
                : await sender.Send(new DeclineRefundRequestCommand(CommandHelpers.ActorId, purchase.OrganizationId, requestId, "No"));
            return answer;
        }));

        results.Count(r => r.IsSuccess).Should().Be(1);
        OrderRefund refund = (await RefundsOfAsync(purchase.OrderId)).Should().ContainSingle().Subject;
        SentToPayments(purchase.OrderId).Should().Be(refund.Status == OrderRefundStatus.Declined ? 0m : 40m);
    }

    [Fact]
    public async Task ADeclinedRequest_LeavesTheTicketsValid_AndTellsTheBuyerWhy()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync();

        (await DeclineAsync(purchase, requestId)).IsSuccess.Should().BeTrue();

        (await TicketsOfAsync(purchase.OrderId)).Should().HaveCount(2);
        SentToPayments(purchase.OrderId).Should().Be(0m);
        await Service<RefundNotices>().DeclinedAsync(requestId, CancellationToken.None);
        Service<RecordingEmailSender>().Sent.Should().Contain(m => m.TextBody.Contains("Sold out, we can't resell it") && m.TextBody.Contains("still valid"));
    }

    [Fact]
    public async Task ADecline_NeedsAReason()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync();

        (await DeclineAsync(purchase, requestId, " ")).Error.Should().BeOfType<ValidationError>();
    }

    [Fact]
    public async Task ABuyer_CannotAskForever()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync();
        await DeclineAsync(purchase, requestId);
        for (int i = 1; i < OrderRefund.MaxDeclinedRequests; i++)
        {
            await DeclineAsync(purchase, (await AskAsync(purchase)).Value.Id);
        }

        (await AskAsync(purchase)).Error.Should().Be(OrderRefundErrors.DeclinedTooOften);

        // The organizer can still change their mind.
        (await RefundAsync(purchase, purchase.TicketIds)).IsSuccess.Should().BeTrue();
    }

    private Task<Result<RefundResponse>> RefundAsync(Purchase purchase, IReadOnlyCollection<Guid> tickets, Guid? actorId = null, Guid? organizationId = null) =>
        Sender.Send(new RefundTicketsCommand(actorId ?? CommandHelpers.ActorId, organizationId ?? purchase.OrganizationId, purchase.OrderId, tickets, "Goodwill"));

    [Fact]
    public async Task TheOrganizer_CanRefundAnything_WhateverThePolicySays()
    {
        Purchase purchase = await BuyAsync(policy: RefundPolicy.None);
        await StartAtAsync(purchase.EventId, -20);
        await Sender.Send(new MarkTicketUsedCommand(purchase.TicketIds[0], DateTime.UtcNow));

        Result<RefundResponse> refund = await RefundAsync(purchase, [purchase.TicketIds[0]]);

        refund.Value.Amount.Should().Be(20m);

        // The event is over: its places don't go back on sale.
        (await AvailableAsync(purchase.TierId)).Should().Be(Stock - 2m);
    }

    [Fact]
    public async Task AnOrganizersRefund_AnswersTheOpenRequest_AboutTheSameTickets()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync();

        (await RefundAsync(purchase, purchase.TicketIds)).IsSuccess.Should().BeTrue();

        (await RefundsOfAsync(purchase.OrderId)).Single(r => r.Id == requestId).Status.Should().Be(OrderRefundStatus.Superseded);
        (await ApproveAsync(purchase, requestId)).Error.Should().Be(OrderRefundErrors.AlreadyAnswered);
        SentToPayments(purchase.OrderId).Should().Be(40m);
    }

    [Fact]
    public async Task ApprovingWhatIsLeft_PaysOnlyForThat()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync(quantity: 3m);
        (await RefundAsync(purchase, [purchase.TicketIds[0]])).IsSuccess.Should().BeTrue();

        (await Sender.Send(new GetRefundRequestsQuery(CommandHelpers.ActorId, purchase.OrganizationId))).Value
            .Should().ContainSingle(r => r.RefundId == requestId && r.Tickets == 2 && r.Amount == 40m);
        (await ApproveAsync(purchase, requestId)).Value.Amount.Should().Be(40m);
        SentToPayments(purchase.OrderId).Should().Be(60m);
    }

    [Fact]
    public async Task OnlyTheFinanceTeam_OfThatOrganization_MovesMoney()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync();
        Guid doorStaff = Guid.CreateVersion7(), rival = Guid.CreateVersion7(), rivalOrganization = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(doorStaff, purchase.OrganizationId, OrganizationRole.DoorStaff);
        await Sender.JoinOrganizationAsync(rival, rivalOrganization);

        foreach (Guid actor in (Guid[])[doorStaff, rival, purchase.BuyerId])
        {
            (await ApproveAsync(purchase, requestId, actor)).Error.Should().Be(OrganizationAccess.Denied);
            (await RefundAsync(purchase, purchase.TicketIds, actor)).Error.Should().Be(OrganizationAccess.Denied);
            (await Sender.Send(new GetRefundRequestsQuery(actor, purchase.OrganizationId))).Error.Should().Be(OrganizationAccess.Denied);
        }

        // Somebody else's order named inside one's own organization looks like a missing one.
        (await RefundAsync(purchase, purchase.TicketIds, rival, rivalOrganization)).Error.Should().Be(OrderErrors.NotFound(purchase.OrderId));
        (await Sender.Send(new GetOrderRefundsQuery(rival, rivalOrganization, purchase.OrderId))).Error.Should().Be(OrderErrors.NotFound(purchase.OrderId));
        (await Sender.Send(new ApproveRefundRequestCommand(rival, rivalOrganization, requestId, null))).Error.Should().Be(OrderRefundErrors.NotFound);
        (await Sender.Send(new DeclineRefundRequestCommand(rival, rivalOrganization, requestId, "No"))).Error.Should().Be(OrderRefundErrors.NotFound);
        SentToPayments(purchase.OrderId).Should().Be(0m);
    }

    [Fact]
    public async Task TheTaskList_HidesTheBuyersAddress()
    {
        (Purchase purchase, Guid requestId) = await AskedAsync();

        RefundTask task = (await Sender.Send(new GetRefundRequestsQuery(CommandHelpers.ActorId, purchase.OrganizationId))).Value.Single();

        task.Should().BeEquivalentTo(new { RefundId = requestId, purchase.OrderId, Status = "Requested", Tickets = 2, Amount = 40m, Currency = "USD", Reason = "I'm ill" });
        task.BuyerEmail.Should().Contain("•");
    }
}
