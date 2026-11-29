#pragma warning disable S125
using Bogus;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Organizations.ApplySellerChange;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Events.CreateEvent;
using FluentAssertions;
using MediatR;

namespace Evently.IntegrationTests.Abstractions;

internal static class CommandHelpers
{
    internal static async Task CreateEventAsync(
        this ISender sender,
        Guid eventId,
        Guid ticketTypeId,
        decimal quantity)
    {
        var faker = new Faker();

        var ticketType = new TicketTypeRequest(
            ticketTypeId,
            eventId,
            faker.Music.Genre(),
            faker.Random.Decimal(),
            "USD",
            quantity);

        // Paid tickets need a seller of record; replicate a ready one the way the Events module would.
        var organizationId = Guid.CreateVersion7();
        Result seller = await sender.Send(new ApplySellerChangeCommand(
            new SellerSnapshot(organizationId, "Test Promotions", 1, "Test Promotions GmbH", "DE", "DE123456789",
                "Teststraße 1, 10115 Berlin", "billing@evently.test", VatRegistered: true,
                Evently.Common.Domain.Organizations.SellerAgreementVersion.Current, "Europe/Berlin"),
            DateTime.UtcNow));
        seller.IsSuccess.Should().BeTrue();

        Result result = await sender.Send(new CreateEventCommand(
            eventId,
            organizationId,
            faker.Music.Genre(),
            faker.Music.Genre(),
            faker.Address.FullAddress(),
            DateTime.UtcNow,
            null,
            [ticketType]));

        result.IsSuccess.Should().BeTrue();
    }
}
#pragma warning restore S125
