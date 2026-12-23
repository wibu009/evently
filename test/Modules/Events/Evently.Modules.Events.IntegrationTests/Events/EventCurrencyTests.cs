using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Payments;
using Evently.Modules.Events.Application.Events.ChangeEventCurrency;
using Evently.Modules.Events.Application.Events.CreateEvent;
using Evently.Modules.Events.Application.Events.GetEvent;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Payments.SyncReplicas;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Application.TicketTypes.GetTicketTypes;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.Domain.Payments;
using Evently.Modules.Events.Domain.TicketTypes;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Evently.Modules.Events.IntegrationTests.Events;

public class EventCurrencyTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const int Active = PaymentConnectionReplica.ActiveStatus;
    private const int Disabled = 3;

    private async Task<Guid> DraftAsync(string? currency, Guid? organizationId = null) =>
        await Sender.CreateEventAsync(await Sender.CreateCategoryAsync(Faker.Music.Genre()), organizationId: organizationId, currency: currency);

    private Task<Result<Guid>> AddTierAsync(Guid eventId, decimal price, string currency, decimal quantity = 20m) =>
        Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "GA", price, currency, quantity));

    private Task<Result> PublishAsync(Guid eventId) =>
        Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, eventId, CommandHelpers.Attestation));

    private async Task<string> CurrencyOfAsync(Guid eventId) => (await Sender.Send(new GetEventQuery(eventId))).Value.Currency;

    [Fact]
    public async Task ANewEvent_SellsInTheCurrencyOfTheSellersCountry()
    {
        (await CurrencyOfAsync(await DraftAsync(currency: null))).Should().Be("EUR", "the test seller is German");
        (await CurrencyOfAsync(await DraftAsync(currency: "vnd"))).Should().Be("VND", "the organizer may choose another one");
    }

    [Fact]
    public async Task AnUnknownCurrency_IsRefused()
    {
        Guid category = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid organization = await Sender.CreateOrganizationAsync();

        Result<Guid> created = await Sender.Send(new CreateEventCommand(
            CommandHelpers.ActorId, organization, category, "Show", "Show", "Here", DateTime.UtcNow.AddDays(3), null, "XXX"));
        created.IsFailure.Should().BeTrue();

        Result changed = await Sender.Send(new ChangeEventCurrencyCommand(CommandHelpers.ActorId, await DraftAsync("USD"), "XXX"));
        changed.IsFailure.Should().BeTrue();
    }

    [Fact]
    public async Task ATier_InAnotherCurrency_IsRefused_ByTheHandlerAndTheDatabase()
    {
        Guid eventId = await DraftAsync("USD");

        (await AddTierAsync(eventId, 500_000m, "VND")).Error.Should().Be(TicketTypeErrors.CurrencyMismatch("USD"));

        Guid tier = (await AddTierAsync(eventId, 20m, "USD")).Value;
        Func<Task> bypass = () => DbContext.Database.ExecuteSqlAsync($"UPDATE events.ticket_types SET currency = 'VND' WHERE id = {tier}");
        (await bypass.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(PostgresErrorCodes.ForeignKeyViolation);
    }

    [Fact]
    public async Task ChangingADraft_MovesItsTiers_AndPublishingChecksThePricesAgain()
    {
        Guid eventId = await DraftAsync("USD");
        (await AddTierAsync(eventId, 20m, "USD")).IsSuccess.Should().BeTrue();

        (await Sender.Send(new ChangeEventCurrencyCommand(CommandHelpers.ActorId, eventId, "VND"))).IsSuccess.Should().BeTrue();

        IReadOnlyCollection<Application.TicketTypes.GetTicketType.TicketTypeResponse> tiers = (await Sender.Send(new GetTicketTypesQuery(eventId))).Value;
        tiers.Should().ContainSingle().Which.Currency.Should().Be("VND");

        // Twenty dollars became twenty dong: nobody meant that.
        (await PublishAsync(eventId)).Error.Code.Should().Be("TicketTypes.PriceOutOfRange");
    }

    [Fact]
    public async Task ChangingTheCurrency_IsNotAWayAroundTheSalesLimit()
    {
        // About 2,000 dollars worth of tickets in VND; the same numbers in USD would be 50 million.
        Guid eventId = await DraftAsync("VND");
        (await AddTierAsync(eventId, 1_000_000m, "VND", quantity: 45m)).IsSuccess.Should().BeTrue();
        (await Sender.Send(new ChangeEventCurrencyCommand(CommandHelpers.ActorId, eventId, "USD"))).IsSuccess.Should().BeTrue();

        (await PublishAsync(eventId)).Error.Code.Should().Be(OrganizationErrors.PaidValueLimit(1m, 1, "USD").Code);
    }

    [Fact]
    public async Task APublishedEvent_KeepsItsCurrency()
    {
        Guid eventId = await DraftAsync("USD");
        (await AddTierAsync(eventId, 20m, "USD")).IsSuccess.Should().BeTrue();
        (await PublishAsync(eventId)).IsSuccess.Should().BeTrue();

        (await Sender.Send(new ChangeEventCurrencyCommand(CommandHelpers.ActorId, eventId, "EUR"))).Error.Should().Be(EventErrors.CurrencyLocked);
        (await CurrencyOfAsync(eventId)).Should().Be("USD");
    }

    [Fact]
    public async Task PublishingAndChangingTheCurrencyAtOnce_NeverSellsUncheckedPrices()
    {
        // Published after the change was allowed: the conditional write refuses it.
        Guid first = await DraftAsync("USD");
        await using (AsyncServiceScope scope = Factory.Services.CreateAsyncScope())
        {
            IEventRepository repository = scope.ServiceProvider.GetRequiredService<IEventRepository>();
            Event draft = (await repository.GetAsync(first, CancellationToken.None))!;
            draft.ChangeCurrency("EUR").IsSuccess.Should().BeTrue();
            await DbContext.Database.ExecuteSqlAsync($"UPDATE events.events SET status = 1 WHERE id = {first}");

            (await repository.TrySaveDraftCurrencyAsync(draft, CancellationToken.None)).Should().BeFalse();
        }

        (await CurrencyOfAsync(first)).Should().Be("USD");

        // Changed after publishing had checked the prices: saving the publication fails.
        Guid second = await DraftAsync("USD");
        Event publishing = await DbContext.Set<Event>().SingleAsync(e => e.Id == second);
        publishing.Publish(DateTime.UtcNow).IsSuccess.Should().BeTrue();
        await using (AsyncServiceScope scope = Factory.Services.CreateAsyncScope())
        {
            MediatR.ISender other = scope.ServiceProvider.GetRequiredService<MediatR.ISender>();
            (await other.Send(new ChangeEventCurrencyCommand(CommandHelpers.ActorId, second, "EUR"))).IsSuccess.Should().BeTrue();
        }

        Func<Task> save = () => DbContext.SaveChangesAsync();
        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task OnlyTheTeam_CanChangeTheCurrency()
    {
        Guid organization = await Sender.CreateOrganizationAsync();
        Guid eventId = await DraftAsync("USD", organization);
        var rival = Guid.CreateVersion7();
        await Sender.CreateOrganizationAsync(ownerId: rival);
        var doorStaff = Guid.CreateVersion7();
        await Sender.AddMemberReplicaAsync(organization, doorStaff, OrganizationRole.DoorStaff);

        Result foreign = await Sender.Send(new ChangeEventCurrencyCommand(rival, eventId, "EUR"));
        Result missing = await Sender.Send(new ChangeEventCurrencyCommand(rival, Guid.CreateVersion7(), "EUR"));
        Result door = await Sender.Send(new ChangeEventCurrencyCommand(doorStaff, eventId, "EUR"));

        foreign.Error.Should().Be(OrganizationErrors.AccessDenied);
        missing.Error.Should().Be(foreign.Error, "a foreign event must look like a missing one");
        door.Error.Should().Be(OrganizationErrors.AccessDenied);
        (await CurrencyOfAsync(eventId)).Should().Be("USD");
    }

    [Fact]
    public async Task PaidTickets_NeedAGatewayThatTakesTheCurrency()
    {
        Guid organization = await Sender.CreateOrganizationAsync();
        var connection = Guid.CreateVersion7();
        DateTime connectedAt = DateTime.UtcNow;
        Task ApplyAsync(int status, string currencies, DateTime at) =>
            Sender.Send(new ApplyPaymentConnectionChangeCommand(connection, organization, status, currencies, at));

        Guid paid = await DraftAsync("VND", organization);
        (await AddTierAsync(paid, 250_000m, "VND")).IsSuccess.Should().BeTrue();
        Guid free = await DraftAsync("VND", organization);
        (await AddTierAsync(free, 0m, "VND")).IsSuccess.Should().BeTrue();

        await ApplyAsync(Active, "USD,EUR", connectedAt);
        (await PublishAsync(paid)).Error.Should().Be(EventErrors.PaymentGatewayCurrency("VND"));
        (await PublishAsync(free)).IsSuccess.Should().BeTrue();

        // A late, older message changes nothing; a newer one does.
        await ApplyAsync(Active, "VND", connectedAt.AddMinutes(-1));
        (await PublishAsync(paid)).Error.Should().Be(EventErrors.PaymentGatewayCurrency("VND"));
        await ApplyAsync(Active, "USD,VND", connectedAt.AddMinutes(1));
        await ApplyAsync(Active, "USD,VND", connectedAt.AddMinutes(1));
        (await PublishAsync(paid)).IsSuccess.Should().BeTrue();

        // Without an active gateway the platform's own takes the payments, unless the platform requires an own one.
        await ApplyAsync(Disabled, "USD,VND", connectedAt.AddMinutes(2));
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        IReadOnlyList<PaymentConnectionReplica> active = await scope.ServiceProvider
            .GetRequiredService<IPaymentConnectionReplicaStore>().GetActiveAsync(organization, CancellationToken.None);
        PaymentAvailability.Check(active, "VND", requireOwnConnection: false).IsSuccess.Should().BeTrue();
        PaymentAvailability.Check(active, "VND", requireOwnConnection: true).Error.Should().Be(EventErrors.PaymentGatewayRequired);
    }

    [Fact]
    public async Task TheMigration_KeepsOldEvents_AndTheirPrices()
    {
        await CleanDatabaseAsync();
        IMigrator migrator = DbContext.GetService<IMigrator>();

        Guid legacyVnd = await DraftAsync("USD");
        Guid withoutTiers = await DraftAsync("USD");
        Guid mixedDraft = await DraftAsync("USD");
        Guid mixedOnSale = await DraftAsync("USD");
        foreach (Guid eventId in new[] { legacyVnd, mixedDraft, mixedOnSale })
        {
            await AddTierAsync(eventId, 10m, "USD");
            await AddTierAsync(eventId, 30m, "USD");
        }

        try
        {
            await migrator.MigrateAsync("20261222124854_Event_Page_Content_Blocks");
            await DbContext.Database.ExecuteSqlAsync(
                $"""
                UPDATE events.ticket_types SET currency = ' vnd', price = price * 10000 WHERE event_id = {legacyVnd};
                UPDATE events.ticket_types SET currency = 'EUR' WHERE event_id = {mixedDraft} AND price = 30;
                UPDATE events.ticket_types SET currency = 'EUR' WHERE event_id = {mixedOnSale} AND price = 10;
                UPDATE events.events SET status = 1 WHERE id = {mixedOnSale};
                CREATE SCHEMA payments;
                CREATE TABLE payments.payment_connections (id uuid, organization_id uuid, status int, supported_currencies text, created_at_utc timestamptz);
                INSERT INTO payments.payment_connections VALUES (gen_random_uuid(), gen_random_uuid(), 1, 'USD,EUR', now());
                """);
        }
        finally
        {
            await migrator.MigrateAsync();
            await DbContext.Database.ExecuteSqlAsync($"DROP SCHEMA IF EXISTS payments CASCADE");
        }

        async Task<string[]> TiersAsync(Guid eventId) =>
            [.. (await DbContext.Set<TicketType>().AsNoTracking().Where(t => t.EventId == eventId).OrderBy(t => t.Price).ToListAsync())
                .Select(t => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{t.Price:0} {t.Currency}"))];

        (await CurrencyOfAsync(legacyVnd)).Should().Be("VND");
        (await TiersAsync(legacyVnd)).Should().Equal("100000 VND", "300000 VND");
        (await CurrencyOfAsync(withoutTiers)).Should().Be("EUR", "the seller is German");
        (await CurrencyOfAsync(mixedDraft)).Should().Be("EUR");
        (await TiersAsync(mixedDraft)).Should().Equal("10 EUR", "30 EUR");
        (await CurrencyOfAsync(mixedOnSale)).Should().Be("USD");
        (await TiersAsync(mixedOnSale)).Should().Equal(["10 EUR", "30 USD"], "buyers have already seen these prices");
        (await DbContext.Set<PaymentConnectionReplica>().AsNoTracking().ToListAsync())
            .Should().ContainSingle(c => c.SupportedCurrencies == "USD,EUR");

        // Even with old mixed rows around, new ones are refused.
        Func<Task> mix = () => DbContext.Database.ExecuteSqlAsync($"UPDATE events.ticket_types SET currency = 'USD' WHERE event_id = {legacyVnd}");
        await mix.Should().ThrowAsync<PostgresException>();
    }
}
