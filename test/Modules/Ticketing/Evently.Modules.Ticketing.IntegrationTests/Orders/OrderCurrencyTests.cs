using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Ticketing.IntegrationTests.Orders;

/// <summary>An order is charged as one amount in one currency, so its tickets must all be priced in that currency.</summary>
public class OrderCurrencyTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    private async Task<Guid> TierAsync(decimal price, string currency)
    {
        var ticketTypeId = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), ticketTypeId, 10m, price: price, currency: currency);

        return ticketTypeId;
    }

    [Fact]
    public async Task Cart_ShouldRefuse_ASecondCurrency()
    {
        await CleanDatabaseAsync();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Guid dollars = await TierAsync(500m, "USD");
        Guid dong = await TierAsync(20_000m, "VND");
        (await Sender.Send(new AddItemToCartCommand(customerId, dollars, 1m))).IsSuccess.Should().BeTrue();

        Result second = await Sender.Send(new AddItemToCartCommand(customerId, dong, 1m));

        second.IsFailure.Should().BeTrue();
        second.Error.Code.Should().Be("Carts.DifferentCurrency");
    }

    [Theory]
    [InlineData(500, "USD", 20_000, "VND")]
    [InlineData(20_000, "VND", 500, "USD")]
    public async Task Checkout_ShouldRefuse_ACartThatAlreadyMixesCurrencies(int firstPrice, string first, int secondPrice, string second)
    {
        await CleanDatabaseAsync();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Guid[] tiers = [await TierAsync(firstPrice, first), await TierAsync(secondPrice, second)];

        // A cart filled before the rule existed, or by a client that lies about the currency.
        using IServiceScope scope = _factory.Services.CreateScope();
        CartService carts = scope.ServiceProvider.GetRequiredService<CartService>();
        foreach (Guid tier in tiers)
        {
            await carts.AddItemAsync(
                customerId,
                new CartItem { TicketTypeId = tier, OrganizationId = CommandHelpers.OrganizationId, Quantity = 1m, Price = 1m, Currency = "USD" });
        }

        Result<Guid> order = await Sender.Send(new CreateOrderCommand(customerId));

        order.IsFailure.Should().BeTrue();
        order.Error.Code.Should().Be("Orders.MixedCurrencies");
        (await DbContext.Set<Order>().AnyAsync(o => o.CustomerId == customerId)).Should().BeFalse("nothing may be charged");
        (await DbContext.Set<TicketType>().AsNoTracking().Where(t => tiers.Contains(t.Id)).ToListAsync())
            .Should().OnlyContain(t => t.AvailableQuantity == 10m, "the refused order must not keep the tickets");
    }
}
