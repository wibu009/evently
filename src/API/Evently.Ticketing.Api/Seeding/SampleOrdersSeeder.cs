using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Carts.ClearCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Application.Payments.ReconcilePayment;
using Evently.Modules.Ticketing.Application.Payments.RefundPayment;
using Evently.Modules.Ticketing.Application.Payments.StartPayment;
using MediatR;

namespace Evently.Ticketing.Api.Seeding;

/// <summary>
/// Development only: places sample orders so Studio's sales pages and the Console's platform revenue have
/// something to show. It runs only when ALL of these hold:
///   * the host environment is Development (and the service is only registered there);
///   * <c>SampleData:Enabled</c> is true (appsettings.Development.json);
///   * the fake payment gateway is active (<see cref="IPaymentSimulator"/> is registered only for it).
///
/// Orders go through the real flow — cart, order, payment session, simulated card, reconcile — so the revenue
/// ledger, platform fees, the ticket-issuing saga and the storefront's sales counters all update exactly as for
/// a real purchase. The catalog and the fans come from Evently.Api's sample seeder, replicated here through
/// integration events, so this waits until they arrive. Skipped once any order exists.
/// </summary>
internal sealed class SampleOrdersSeeder(
    IServiceScopeFactory serviceScopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<SampleOrdersSeeder> logger) : BackgroundService
{
    private const int MinimumFans = 8;
    private const int MinimumEvents = 15;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromMinutes(8);

    private sealed record Fan(Guid Id, string Email);

    private sealed record Tier(Guid TierId, Guid EventId, string EventTitle, string TierName, decimal Price, decimal Available);

    private enum Outcome
    {
        Paid,
        AwaitingPayment,
        Declined,
        PaidThenRefunded
    }

    private sealed record PlannedOrder(Fan Fan, Tier Tier, decimal Quantity, Outcome Outcome);

    /// <summary>Group bookings placed last, so the demo organizer crosses the free allowance and later sales pay a fee.</summary>
    private static readonly (string Event, string Tier, decimal Quantity)[] GroupBookings =
    [
        ("Future Tech Summit 2026", "Standard Pass", 10),
        ("Summer Sound Festival 2026", "VIP Terrace", 4),
        ("Future Tech Summit 2026", "Executive Pass", 2),
        ("Summer Sound Festival 2026", "General Admission", 6),
        ("Future Tech Summit 2026", "Standard Pass", 8),
        ("Wine Harvest Evening", "Grand Cru", 2),
        ("City Night Run 10K", "Runner + Shirt", 4)
    ];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!environment.IsDevelopment() || !configuration.GetValue("SampleData:Enabled", false))
        {
            return;
        }

        try
        {
            await SeedAsync(stoppingToken);
        }
#pragma warning disable CA1031 // Sample data is a development convenience: it must never take the API down.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            logger.LogError(exception, "Sample orders seeding failed; the API keeps running");
        }
    }

    private async Task SeedAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = serviceScopeFactory.CreateAsyncScope();
        IPaymentSimulator? simulator = scope.ServiceProvider.GetService<IPaymentSimulator>();
        if (simulator is null)
        {
            logger.LogInformation("Sample orders skipped: they need the fake payment gateway");
            return;
        }

        IDbConnectionFactory database = scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();
        if (await AnyOrdersAsync(database, cancellationToken))
        {
            logger.LogInformation("Sample orders skipped: orders already exist");
            return;
        }

        (List<Fan> Fans, List<Tier> Tiers, Guid? OrganizerId)? catalog = await WaitForCatalogAsync(database, cancellationToken);
        if (catalog is null || await AnyOrdersAsync(database, cancellationToken))
        {
            return;
        }

        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();
        List<PlannedOrder> plan = Plan(catalog.Value.Fans, catalog.Value.Tiers);

        var counts = new Dictionary<Outcome, int>();
        foreach (PlannedOrder order in plan)
        {
            if (await PlaceAsync(sender, simulator, order, catalog.Value.OrganizerId, cancellationToken))
            {
                counts[order.Outcome] = counts.GetValueOrDefault(order.Outcome) + 1;
            }
        }

        logger.LogInformation(
            "Seeded sample orders: {Paid} paid, {Refunded} refunded, {Awaiting} awaiting payment, {Declined} declined",
            counts.GetValueOrDefault(Outcome.Paid),
            counts.GetValueOrDefault(Outcome.PaidThenRefunded),
            counts.GetValueOrDefault(Outcome.AwaitingPayment),
            counts.GetValueOrDefault(Outcome.Declined));
    }

    /// <summary>
    /// A deterministic spread (no randomness, so every fresh stack looks the same): one to four orders per event,
    /// mostly one to three tickets, mostly paid — plus a few that are still awaiting payment, declined or refunded.
    /// </summary>
    private static List<PlannedOrder> Plan(List<Fan> fans, List<Tier> tiers)
    {
        var plan = new List<PlannedOrder>();
        var remaining = tiers.ToDictionary(t => t.TierId, t => t.Available);

        void Add(Fan fan, Tier tier, decimal quantity, Outcome outcome)
        {
            // Keep stock visible on the page: never sell a tier below a few seats.
            decimal allowed = Math.Min(quantity, remaining[tier.TierId] - 3);
            if (allowed < 1)
            {
                return;
            }

            remaining[tier.TierId] -= allowed;
            plan.Add(new PlannedOrder(fan, tier, allowed, outcome));
        }

        var events = tiers.GroupBy(t => t.EventId).OrderBy(g => g.First().EventTitle, StringComparer.Ordinal).ToList();
        int sequence = 0;
        for (int i = 0; i < events.Count; i++)
        {
            var eventTiers = events[i].OrderBy(t => t.Price).ToList();
            int orders = 1 + (i % 3) + (i % 2);
            for (int k = 0; k < orders; k++, sequence++)
            {
                Fan fan = fans[((i * 3) + (k * 7)) % fans.Count];
                Tier tier = eventTiers[(i + k) % eventTiers.Count];
                decimal quantity = tier.Available < 40 ? 1 : 1 + ((i + (2 * k)) % 3);
                Outcome outcome = sequence switch
                {
                    _ when sequence % 11 == 5 => Outcome.AwaitingPayment,
                    _ when sequence % 13 == 7 => Outcome.Declined,
                    _ when sequence % 17 == 3 => Outcome.PaidThenRefunded,
                    _ => Outcome.Paid
                };

                Add(fan, tier, quantity, outcome);
            }
        }

        for (int g = 0; g < GroupBookings.Length; g++)
        {
            (string eventTitle, string tierName, decimal quantity) = GroupBookings[g];
            Tier? tier = tiers.FirstOrDefault(t =>
                string.Equals(t.EventTitle, eventTitle, StringComparison.Ordinal) &&
                string.Equals(t.TierName, tierName, StringComparison.Ordinal));
            if (tier is not null)
            {
                Add(fans[(g * 5 + 2) % fans.Count], tier, quantity, Outcome.Paid);
            }
        }

        return plan;
    }

    private async Task<bool> PlaceAsync(
        ISender sender,
        IPaymentSimulator simulator,
        PlannedOrder order,
        Guid? organizerId,
        CancellationToken cancellationToken)
    {
        string what = $"{order.Quantity} × {order.Tier.TierName} ({order.Tier.EventTitle}) for {order.Fan.Email}";

        // A fan's cart holds one organizer at a time; start every order from an empty cart.
        await sender.Send(new ClearCartCommand(order.Fan.Id), cancellationToken);

        Result added = await sender.Send(new AddItemToCartCommand(order.Fan.Id, order.Tier.TierId, order.Quantity), cancellationToken);
        if (!Succeeded(added, "add to cart", what))
        {
            return false;
        }

        Result<Guid> created = await sender.Send(new CreateOrderCommand(order.Fan.Id), cancellationToken);
        if (!Succeeded(created, "create the order", what))
        {
            await sender.Send(new ClearCartCommand(order.Fan.Id), cancellationToken);
            return false;
        }

        Result<PaymentSessionResponse> session = await sender.Send(new StartPaymentCommand(created.Value, order.Fan.Id), cancellationToken);
        if (!Succeeded(session, "open the payment for", what))
        {
            return false;
        }

        if (order.Outcome == Outcome.AwaitingPayment)
        {
            // Left at checkout: the hold expires on its own like an abandoned cart.
            return true;
        }

        await simulator.CompleteAsync(session.Value.ClientSecret, approve: order.Outcome != Outcome.Declined, cancellationToken);

        Result<PaymentStatusResponse> status = await sender.Send(
            new ReconcilePaymentCommand(OrderId: created.Value, CustomerId: order.Fan.Id),
            cancellationToken);
        if (!Succeeded(status, "settle the payment for", what))
        {
            return false;
        }

        if (order.Outcome == Outcome.PaidThenRefunded && organizerId is { } actor)
        {
            // Refunded by the organizer from Studio, so the ledger books the negative line and returns the fee.
            return Succeeded(
                await sender.Send(new RefundPaymentCommand(actor, status.Value.PaymentId, Amount: null), cancellationToken),
                "refund",
                what);
        }

        return true;
    }

    private async Task<(List<Fan> Fans, List<Tier> Tiers, Guid? OrganizerId)?> WaitForCatalogAsync(
        IDbConnectionFactory database,
        CancellationToken cancellationToken)
    {
        DateTime giveUpAt = DateTime.UtcNow + GiveUpAfter;
        while (!cancellationToken.IsCancellationRequested)
        {
            await using DbConnection connection = await database.OpenConnectionAsync(cancellationToken);

            List<Fan> fans = (await connection.QueryAsync<Fan>(
                """
                SELECT id AS Id, email AS Email
                FROM ticketing.customers
                WHERE email LIKE '%@fans.evently.local' OR email = 'member@evently.local'
                ORDER BY email
                """)).AsList();

            // Suspended organizers can't sell: wait until their status has replicated, then leave them out.
            int organizationStatuses = await connection.ExecuteScalarAsync<int>("SELECT count(*) FROM ticketing.organizations");

            // Paid sales need the seller of record; wait until the sellers that can sell have replicated.
            int readySellers = await connection.ExecuteScalarAsync<int>("SELECT count(*) FROM ticketing.sellers WHERE accepted_agreement_version = '" + Evently.Common.Domain.Organizations.SellerAgreementVersion.Current + "'");

            List<Tier> tiers = (await connection.QueryAsync<Tier>(
                """
                SELECT tt.id AS TierId, tt.event_id AS EventId, e.title AS EventTitle, tt.name AS TierName,
                       tt.price AS Price, tt.available_quantity AS Available
                FROM ticketing.ticket_types tt
                JOIN ticketing.events e ON e.id = tt.event_id
                LEFT JOIN ticketing.organizations o ON o.organization_id = e.organization_id
                JOIN ticketing.sellers s ON s.organization_id = e.organization_id AND s.accepted_agreement_version IS NOT NULL
                WHERE NOT e.canceled AND e.start_at_utc > now() AND COALESCE(o.status, 0) <> 2
                ORDER BY e.title, tt.price
                """)).AsList();

            int events = tiers.Select(t => t.EventId).Distinct().Count();
            if (fans.Count >= MinimumFans && events >= MinimumEvents && organizationStatuses >= 2 && readySellers >= 2)
            {
                Guid? organizerId = await connection.ExecuteScalarAsync<Guid?>(
                    "SELECT id FROM ticketing.customers WHERE email = 'organizer@evently.local'");

                return (fans, tiers, organizerId);
            }

            if (DateTime.UtcNow > giveUpAt)
            {
                logger.LogWarning(
                    "Sample orders skipped: the sample catalog never arrived ({Fans} fans, {Events} events)",
                    fans.Count,
                    events);
                return null;
            }

            await Task.Delay(PollInterval, cancellationToken);
        }

        return null;
    }

    private static async Task<bool> AnyOrdersAsync(IDbConnectionFactory database, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await database.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>("SELECT EXISTS (SELECT 1 FROM ticketing.orders)");
    }

    private bool Succeeded(Result result, string action, string subject)
    {
        if (result.IsFailure)
        {
            logger.LogWarning("Sample orders: could not {Action} {Subject}: {Error}", action, subject, result.Error.Description);
        }

        return result.IsSuccess;
    }
}
