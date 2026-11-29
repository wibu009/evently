using Bogus;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Customers.CreateCustomer;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Events.CreateEvent;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Organizations.ApplyMembershipChange;
using Evently.Modules.Ticketing.Application.Organizations.ApplySellerChange;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Application.Payments.ReconcilePayment;
using Evently.Modules.Ticketing.Application.Payments.StartPayment;
using FluentAssertions;
using MediatR;

namespace Evently.Modules.Ticketing.IntegrationTests.Abstractions;

internal static class CommandHelpers
{
    /// <summary>The organizer every test event belongs to.</summary>
    internal static readonly Guid OrganizationId = Guid.CreateVersion7();

    /// <summary>Owner of <see cref="OrganizationId"/>; organizer-side commands act as this user.</summary>
    internal static readonly Guid ActorId = Guid.CreateVersion7();

    /// <summary>Replicates a membership the way the Events module's integration event does.</summary>
    internal static async Task JoinOrganizationAsync(
        this ISender sender,
        Guid userId,
        Guid organizationId,
        OrganizationRole role = OrganizationRole.Owner)
    {
        Result result = await sender.Send(new ApplyMembershipChangeCommand(organizationId, userId, role, IsMember: true, DateTime.UtcNow));

        result.IsSuccess.Should().BeTrue();
    }

    /// <summary>Replicates the seller of record the way the Events module's integration event does.</summary>
    internal static async Task SetSellerAsync(this ISender sender, Guid organizationId, bool canSellPaidTickets, string legalName = "Test Promotions GmbH")
    {
        var seller = new SellerSnapshot(
            organizationId, "Test Promotions", 1, legalName, "DE", "DE123456789",
            "Teststraße 1, 10115 Berlin", "billing@evently.test", VatRegistered: true,
            canSellPaidTickets ? Common.Domain.Organizations.SellerAgreementVersion.Current : null, "Europe/Berlin");

        Result result = await sender.Send(new ApplySellerChangeCommand(seller, DateTime.UtcNow));

        result.IsSuccess.Should().BeTrue();
    }

    internal static async Task<Guid> CreateCustomerAsync(this ISender sender, Guid customerId)
    {
        var faker = new Faker();
        Result result = await sender.Send(
            new CreateCustomerCommand(
                customerId,
                faker.Internet.Email(),
                faker.Person.FirstName,
                faker.Person.LastName));

        result.IsSuccess.Should().BeTrue();

        return customerId;
    }

    internal static async Task CreateEventWithTicketTypeAsync(
        this ISender sender,
        Guid eventId,
        Guid ticketTypeId,
        decimal quantity,
        Guid? organizationId = null,
        decimal? price = null,
        DateTime? startsAtUtc = null)
    {
        Guid ownerId = organizationId ?? OrganizationId;
        await sender.JoinOrganizationAsync(ActorId, ownerId);
        await sender.SetSellerAsync(ownerId, canSellPaidTickets: true);

        var faker = new Faker();

        var ticketType = new TicketTypeRequest(
            ticketTypeId,
            eventId,
            faker.Music.Genre(),
            price ?? faker.Random.Decimal(),
            "USD",
            quantity);

        Result result = await sender.Send(new CreateEventCommand(
            eventId,
            ownerId,
            faker.Music.Genre(),
            faker.Music.Genre(),
            faker.Address.FullAddress(),
            startsAtUtc ?? DateTime.UtcNow,
            null,
            [ticketType]));

        result.IsSuccess.Should().BeTrue();
    }

    /// <summary>
    /// Pays an order the way a customer does: open the gateway session, complete it at the
    /// (fake) gateway, then let the server re-read the outcome from the gateway.
    /// </summary>
    internal static async Task<PaymentStatusResponse> PayOrderAsync(
        this ISender sender,
        IPaymentSimulator simulator,
        Guid orderId,
        Guid customerId,
        bool approve = true)
    {
        Result<PaymentSessionResponse> session = await sender.Send(new StartPaymentCommand(orderId, customerId));
        session.IsSuccess.Should().BeTrue();

        (await simulator.CompleteAsync(session.Value.ClientSecret, approve)).Should().BeTrue();

        Result<PaymentStatusResponse> status = await sender.Send(new ReconcilePaymentCommand(OrderId: orderId, CustomerId: customerId));
        status.IsSuccess.Should().BeTrue();

        return status.Value;
    }
}
