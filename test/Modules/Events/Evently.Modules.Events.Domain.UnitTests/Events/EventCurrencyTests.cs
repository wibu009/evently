using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;
using FluentAssertions;

namespace Evently.Modules.Events.Domain.UnitTests.Events;

public class EventCurrencyTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    private static Result<Event> Create(string currency) => Event.Create(
        Category.Create("Music"), Guid.CreateVersion7(), "Harbour Lights", "An evening by the water", "1 Harbour Road", Now.AddDays(10), null, currency);

    [Theory]
    [InlineData("DE", "EUR")]
    [InlineData("vn", "VND")]
    [InlineData("JP", "JPY")]
    [InlineData("US", "USD")]
    [InlineData("BR", "USD")] // not one of ours yet
    [InlineData(null, "USD")]
    public void ACountry_SuggestsItsCurrency(string? country, string expected) =>
        Currencies.ForCountry(country).Should().Be(expected);

    [Theory]
    [InlineData("XXX")]
    [InlineData("BTC")]
    [InlineData("")]
    public void AnEvent_OnlySellsInAKnownCurrency(string currency) =>
        Create(currency).Error.Code.Should().Be("TicketTypes.UnsupportedCurrency");

    [Fact]
    public void ATier_TakesTheCurrencyOfItsEvent() =>
        TicketType.Create(Create(" vnd ").Value, "GA", 250_000m, 100m).Value.Currency.Should().Be("VND");

    [Theory]
    [InlineData("VND", "250000.5", "TicketTypes.PriceHasTooManyDecimals")]
    [InlineData("USD", "20.005", "TicketTypes.PriceHasTooManyDecimals")]
    [InlineData("VND", "100", "TicketTypes.PriceOutOfRange")] // 100 dollars that became 100 dong
    [InlineData("USD", "0.10", "TicketTypes.PriceOutOfRange")]
    [InlineData("USD", "-5", "TicketTypes.PriceOutOfRange")]
    [InlineData("VND", "1000000001", "TicketTypes.PriceOutOfRange")]
    public void APrice_MustBeChargeableInTheCurrency(string currency, string price, string expectedError)
    {
        decimal amount = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);
        Event @event = Create(currency).Value;

        TicketType.Create(@event, "GA", amount, 100m).Error.Code.Should().Be(expectedError);

        TicketType free = TicketType.Create(@event, "Free", 0m, 100m).Value;
        free.UpdatePrice(amount).Error.Code.Should().Be(expectedError);
        free.Price.Should().Be(0m);
    }

    [Fact]
    public void TheCurrency_IsFixed_OnceTheEventIsOnSale()
    {
        Event @event = Create("EUR").Value;
        @event.ChangeCurrency("jpy").IsSuccess.Should().BeTrue();
        @event.Currency.Should().Be("JPY");
        @event.ChangeCurrency("XXX").IsFailure.Should().BeTrue();

        @event.Publish(Now).IsSuccess.Should().BeTrue();

        @event.ChangeCurrency("EUR").Error.Should().Be(EventErrors.CurrencyLocked);
        @event.Currency.Should().Be("JPY");
    }

    [Fact]
    public void ScreeningOfHighPrices_UsesTheCurrency()
    {
        // 500,000 VND is a normal ticket of about 20 dollars; 5,000 dollars from an unverified organizer is not.
        EventContentScreener.Screen(Create("VND").Value, isOrganizationVerified: false, 500_000m).Severity.Should().Be(ScreeningSeverity.Clean);
        EventContentScreener.Screen(Create("USD").Value, isOrganizationVerified: false, 5_000m).Severity.Should().Be(ScreeningSeverity.Flagged);
        EventContentScreener
            .Screen(Create("VND").Value, isOrganizationVerified: false, UnverifiedOrganizationLimits.MaxPaidValuePerEvent(SalesLevel.Starter, "VND") + 1m)
            .Severity.Should().Be(ScreeningSeverity.Flagged);
    }
}
