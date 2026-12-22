using Bogus;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Application.Customers.UpsertCustomer;
using Evently.Modules.Payments.Application.Events.UpsertEventSaleWindow;
using Evently.Modules.Payments.Application.Organizations.ApplyMembershipChange;
using Evently.Modules.Payments.Application.Organizations.ApplySellerChange;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Application.Payments.CreatePayment;
using Evently.Modules.Payments.Application.Payments.ReconcilePayment;
using Evently.Modules.Payments.Application.Payments.StartPayment;
using FluentAssertions;
using MediatR;

namespace Evently.Modules.Payments.IntegrationTests.Abstractions;

internal static class CommandHelpers
{
    internal static readonly Guid OrganizationId = Guid.CreateVersion7();
    internal static readonly Guid ActorId = Guid.CreateVersion7();

    internal static async Task JoinOrganizationAsync(
        this ISender sender,
        Guid userId,
        Guid organizationId,
        OrganizationRole role = OrganizationRole.Owner)
    {
        Result result = await sender.Send(new ApplyMembershipChangeCommand(organizationId, userId, role, IsMember: true, DateTime.UtcNow));
        result.IsSuccess.Should().BeTrue();
    }

    internal static async Task SetSellerAsync(this ISender sender, Guid organizationId, string legalName = "Test Promotions GmbH")
    {
        var seller = new SellerSnapshot(
            organizationId,
            "Test Promotions",
            1,
            legalName,
            "DE",
            "DE123456789",
            "Teststraße 1, 10115 Berlin",
            "billing@evently.test",
            VatRegistered: true,
            SellerAgreementVersion.Current,
            "Europe/Berlin");

        Result result = await sender.Send(new ApplySellerChangeCommand(seller, DateTime.UtcNow));
        result.IsSuccess.Should().BeTrue();
    }

    internal static async Task<Guid> CreateCustomerAsync(this ISender sender, Guid customerId)
    {
        var faker = new Faker();
        Result result = await sender.Send(
            new UpsertCustomerCommand(
                customerId,
                faker.Internet.Email(),
                faker.Person.FirstName,
                faker.Person.LastName));

        result.IsSuccess.Should().BeTrue();

        return customerId;
    }

    internal static async Task SeedPublishedEventAsync(
        this ISender sender,
        Guid organizationId,
        DateTime startsAtUtc)
    {
        await sender.JoinOrganizationAsync(ActorId, organizationId);
        await sender.SetSellerAsync(organizationId);
        Result result = await sender.Send(new UpsertEventSaleWindowCommand(Guid.CreateVersion7(), organizationId, startsAtUtc));
        result.IsSuccess.Should().BeTrue();
    }

    internal static async Task<(Guid OrderId, Guid CustomerId, Guid PaymentId)> CreatePendingPaymentAsync(
        this ISender sender,
        decimal amount = 20m,
        string currency = "USD",
        Guid? organizationId = null,
        Guid? customerId = null)
    {
        Guid orgId = organizationId ?? OrganizationId;
        Guid custId = customerId ?? await sender.CreateCustomerAsync(Guid.CreateVersion7());
        var orderId = Guid.CreateVersion7();

        Result<Guid> result = await sender.Send(new CreatePaymentCommand(
            orderId,
            orgId,
            custId,
            amount,
            currency,
            PaymentDueUtc: DateTime.UtcNow.AddMinutes(15)));

        result.IsSuccess.Should().BeTrue();

        return (orderId, custId, result.Value);
    }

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
