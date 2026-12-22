using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Payments.RefundPayment;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Payments.IntegrationTests.Payments;

public class RefundPaymentTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnFailure_WhenPaymentDoesNotExist()
    {
        var command = new RefundPaymentCommand(CommandHelpers.ActorId, Guid.CreateVersion7(), null);

        Result result = await Sender.Send(command);

        result.Error.Should().Be(OrganizationAccess.Denied);
    }

    [Fact]
    public async Task Should_ReturnFailure_WhenPaymentWasNeverCharged()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId);
        (_, _, Guid paymentId) = await Sender.CreatePendingPaymentAsync(organizationId: orgId);

        Result result = await Sender.Send(new RefundPaymentCommand(CommandHelpers.ActorId, paymentId, null));

        result.Error.Should().Be(PaymentErrors.NotSucceeded);
    }

    [Fact]
    public async Task Should_RefundFullAmount_WhenNoAmountIsProvided()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId);
        (Guid orderId, Guid customerId, Guid paymentId) = await Sender.CreatePendingPaymentAsync(25m, organizationId: orgId);
        await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        Result result = await Sender.Send(new RefundPaymentCommand(CommandHelpers.ActorId, paymentId, null));

        result.IsSuccess.Should().BeTrue();
        Payment? payment = await DbContext.Set<Payment>().SingleOrDefaultAsync(p => p.Id == paymentId, CancellationToken.None);
        payment!.AmountRefunded.Should().Be(payment.Amount);
        payment.IsFullyRefunded.Should().BeTrue();
        payment.RefundedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Should_RefundPartially_WhenAmountIsProvided()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId);
        (Guid orderId, Guid customerId, Guid paymentId) = await Sender.CreatePendingPaymentAsync(50m, organizationId: orgId);
        await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        Result result = await Sender.Send(new RefundPaymentCommand(CommandHelpers.ActorId, paymentId, 20m));

        result.IsSuccess.Should().BeTrue();
        Payment? payment = await DbContext.Set<Payment>().SingleOrDefaultAsync(p => p.Id == paymentId, CancellationToken.None);
        payment!.AmountRefunded.Should().Be(20m);
        payment.IsFullyRefunded.Should().BeFalse();
        payment.RefundedAtUtc.Should().BeNull();
    }
}
