using Bogus;
using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Application.Customers.CreateCustomer;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Events.CreateEvent;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Organizations.ApplyMembershipChange;
using Evently.Modules.Ticketing.Application.Organizations.ApplySellerChange;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using Evently.Modules.Ticketing.Domain.Payments;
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
        DateTime? startsAtUtc = null,
        string currency = "USD",
        RefundPolicy refundPolicy = RefundPolicies.Default)
    {
        Guid ownerId = organizationId ?? OrganizationId;
        await sender.JoinOrganizationAsync(ActorId, ownerId);
        await sender.SetSellerAsync(ownerId, canSellPaidTickets: true);

        var faker = new Faker();

        var ticketType = new TicketTypeRequest(
            ticketTypeId,
            eventId,
            faker.Music.Genre(),
            price ?? faker.Random.Int(100, 10_000) / 100m, // whole cents, like every price that can be sold
            currency,
            quantity);

        Result result = await sender.Send(new CreateEventCommand(
            eventId,
            ownerId,
            faker.Music.Genre(),
            faker.Music.Genre(),
            faker.Address.FullAddress(),
            startsAtUtc ?? DateTime.UtcNow,
            null,
            [ticketType],
            RefundPolicy: refundPolicy));

        result.IsSuccess.Should().BeTrue();
    }

    /// <summary>
    /// Simulates the Payments service completing checkout and delivering its integration event
    /// so Ticketing updates the order and its local <see cref="OrderPaymentReplica"/>.
    /// </summary>
    internal static async Task PayOrderAsync(
        this ISender sender,
        FakePaymentsServiceClient fakePayments,
        IOrderPaymentReplicaStore paymentReplicas,
        Guid orderId,
        bool approve = true)
    {
        FakePaymentsServiceClient.FakePaymentEntry? entry = fakePayments.GetByOrderId(orderId);
        OrderPaymentReplica? replica = await paymentReplicas.GetForOrderAsync(orderId);

        Guid paymentId = entry?.PaymentId ?? replica?.Id ?? Guid.CreateVersion7();
        string provider = entry?.Provider ?? replica?.Provider ?? "fake";
        Guid? connectionId = entry?.PaymentConnectionId ?? replica?.PaymentConnectionId;
        decimal amount = entry?.Amount ?? replica?.Amount ?? decimal.Zero;
        decimal? platformFeeCollected = entry?.PlatformFeeCollected ?? replica?.PlatformFeeCollected;
        string currency = entry?.Currency ?? replica?.Currency ?? "USD";

        if (approve)
        {
            fakePayments.MarkSucceeded(orderId);
            Result result = await sender.Send(new ApplyPaymentSucceededCommand(
                paymentId,
                orderId,
                provider,
                connectionId,
                $"fake_tx_{orderId:N}",
                amount,
                platformFeeCollected,
                currency,
                DateTime.UtcNow));

            result.IsSuccess.Should().BeTrue();
        }
        else
        {
            fakePayments.MarkFailed(orderId);
            Result result = await sender.Send(new ApplyPaymentAttemptFailedCommand(
                paymentId,
                orderId,
                "Customer declined payment.",
                1));

            result.IsSuccess.Should().BeTrue();
        }
    }
}
