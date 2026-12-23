using Evently.Common.Domain.Money;
using Evently.Modules.Payments.Infrastructure.Payments;
using FluentAssertions;

namespace Evently.Modules.Payments.IntegrationTests.Payments;

public class CurrencyMinorUnitsTests
{
    /// <summary>A currency with the wrong number of decimals would be charged a hundred times too much or too little.</summary>
    [Fact]
    public void EveryCurrencyWeSellIn_IsSentToTheGateway_InItsSmallestUnit()
    {
        foreach (Currency currency in Currencies.All)
        {
            CurrencyMinorUnits.ToMinorUnits(1m, currency.Code).Should().Be(currency.Decimals == 0 ? 1 : 100, currency.Code);
        }
    }
}
