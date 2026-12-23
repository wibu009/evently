using Evently.Modules.Ticketing.Application.Revenue;
using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.Infrastructure;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.IntegrationTests.Revenue;

public class PlatformFeeOptionsTests
{
    [Fact]
    public async Task ACurrency_CanBeChanged_WithoutTouchingTheOthers()
    {
        await using ServiceProvider services = BuildModule(("Currencies:vnd:FixedPerPaidTicket", "5000"), ("Rate", "0.03"));

        await services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);
        PlatformFeeOptions options = services.GetRequiredService<IOptions<PlatformFeeOptions>>().Value;

        options.For("VND").Should().Be(PlatformFeePolicy.For("VND") with { FixedPerPaidTicket = 5_000m, Rate = 0.03m });
        options.For("USD").Should().Be(PlatformFeePolicy.For("USD") with { Rate = 0.03m });
    }

    [Theory]
    [InlineData("Rate", "1")]
    [InlineData("Rate", "-0.01")]
    [InlineData("Currencies:VND:FixedPerPaidTicket", "-1")]
    [InlineData("Currencies:USD:FreeRevenueThresholdPerYear", "-1")]
    [InlineData("Currencies:XXX:FixedPerPaidTicket", "1")]
    [InlineData("FixedPerPaidTicket", "0.25")] // the old, currency-blind settings
    [InlineData("FreeRevenueThresholdPerYear", "10000")]
    public async Task Startup_RefusesAWrongFeePlan(string key, string value)
    {
        await using ServiceProvider services = BuildModule((key, value));

        Func<Task> start = () => services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

        (await start.Should().ThrowAsync<OptionsValidationException>()).WithMessage("*PlatformFees*");
    }

    private static ServiceProvider BuildModule(params (string Key, string Value)[] fees)
    {
        Dictionary<string, string?> settings = fees.ToDictionary(f => $"Ticketing:PlatformFees:{f.Key}", f => (string?)f.Value);
        settings["ConnectionStrings:writedb"] = "Host=localhost";
        settings["Ticketing:PaymentsService:DefaultPlatformProvider"] = "Fake";

        var services = new ServiceCollection();
        services.AddTicketingModule(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());

        return services.BuildServiceProvider();
    }
}
