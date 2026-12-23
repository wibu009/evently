using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Events.Application.Events.ChangeRefundPolicy;
using Evently.Modules.Events.Application.Events.GetEvent;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Payments.SyncReplicas;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.Domain.Payments;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Events.IntegrationTests.Events;

public class EventRefundPolicyTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<Guid> DraftAsync(Guid? organizationId = null)
    {
        Guid eventId = await Sender.CreateEventAsync(await Sender.CreateCategoryAsync(Faker.Music.Genre()), DateTime.UtcNow.AddDays(60), organizationId);
        (await AddTierAsync(eventId, 0m)).IsSuccess.Should().BeTrue();

        return eventId;
    }

    private Task<Result<Guid>> AddTierAsync(Guid eventId, decimal price) =>
        Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, $"Tier {price}", price, "USD", 20m));

    private Task<Result> ChangeAsync(Guid eventId, RefundPolicy policy, Guid? actorId = null) =>
        Sender.Send(new ChangeRefundPolicyCommand(actorId ?? CommandHelpers.ActorId, eventId, policy));

    private async Task<string> PolicyOfAsync(Guid eventId) => (await Sender.Send(new GetEventQuery(eventId))).Value.RefundPolicy.ToString();

    private async Task PublishAsync(Guid eventId) =>
        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, eventId, CommandHelpers.Attestation))).IsSuccess.Should().BeTrue();

    [Fact]
    public async Task WhatBuyersWerePromised_CanOnlyGetBetter()
    {
        Guid eventId = await DraftAsync();
        (await PolicyOfAsync(eventId)).Should().Be(nameof(RefundPolicy.SevenDays));
        (await ChangeAsync(eventId, RefundPolicy.ThirtyDays)).IsSuccess.Should().BeTrue();
        await PublishAsync(eventId);

        (await ChangeAsync(eventId, RefundPolicy.None)).Error.Should().Be(EventErrors.RefundPolicyLocked);
        (await ChangeAsync(eventId, RefundPolicy.OneDay)).IsSuccess.Should().BeTrue();

        (await PolicyOfAsync(eventId)).Should().Be(nameof(RefundPolicy.OneDay));
    }

    [Fact]
    public async Task AnUnknownPolicy_IsRejected()
    {
        (await ChangeAsync(await DraftAsync(), (RefundPolicy)99)).Error.Should().BeOfType<ValidationError>();
    }

    [Fact]
    public async Task OnlyTheTeam_ChangesThePolicy()
    {
        Guid organization = await Sender.CreateOrganizationAsync();
        Guid eventId = await DraftAsync(organization);
        Guid rival = Guid.CreateVersion7(), doorStaff = Guid.CreateVersion7();
        await Sender.CreateOrganizationAsync(ownerId: rival);
        await Sender.AddMemberReplicaAsync(organization, doorStaff, OrganizationRole.DoorStaff);

        Result foreign = await ChangeAsync(eventId, RefundPolicy.None, rival);
        Result missing = await ChangeAsync(Guid.CreateVersion7(), RefundPolicy.None, rival);

        foreign.Error.Should().Be(OrganizationErrors.AccessDenied);
        missing.Error.Should().Be(foreign.Error, "a foreign event must look like a missing one");
        (await ChangeAsync(eventId, RefundPolicy.None, doorStaff)).Error.Should().Be(OrganizationErrors.AccessDenied);
        (await PolicyOfAsync(eventId)).Should().Be(nameof(RefundPolicy.SevenDays));
    }

    [Fact]
    public async Task ATierAddedAfterPublishing_NeedsAGatewayForItsCurrencyToo()
    {
        Guid organization = await Sender.CreateOrganizationAsync();
        Guid eventId = await DraftAsync(organization);
        await PublishAsync(eventId);
        await Sender.Send(new ApplyPaymentConnectionChangeCommand(
            Guid.CreateVersion7(), organization, PaymentConnectionReplica.ActiveStatus, "VND", DateTime.UtcNow));

        (await AddTierAsync(eventId, 25m)).Error.Should().Be(EventErrors.PaymentGatewayCurrency("USD"));
        (await AddTierAsync(eventId, 0m)).IsSuccess.Should().BeTrue("a free tier needs no gateway");
    }
}
