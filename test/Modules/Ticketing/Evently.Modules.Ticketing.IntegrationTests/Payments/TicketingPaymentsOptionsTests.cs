using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Infrastructure;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.IntegrationTests.Payments;

public class TicketingPaymentsOptionsTests
{
    [Theory]
    [InlineData("Fake", "fake")]
    [InlineData("fake", "fake")]
    [InlineData("Stripe", "stripe")]
    [InlineData(" STRIPE ", "stripe")]
    public async Task PlatformProvider_IsReadInAnyLetterCase(string setting, string key)
    {
        await using ServiceProvider services = BuildModule(setting);

        await services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

        services.GetRequiredService<IOptions<TicketingPaymentsOptions>>().Value.PlatformProviderKey.Should().Be(key);
    }

    [Theory]
    [InlineData("")]
    [InlineData("payos")]
    [InlineData("none")]
    [InlineData("Strpe")]
    public async Task Startup_RefusesAPlatformProviderThatDoesNotExist(string setting)
    {
        await using ServiceProvider services = BuildModule(setting);

        Func<Task> start = () => services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

        (await start.Should().ThrowAsync<OptionsValidationException>()).WithMessage("*DefaultPlatformProvider*");
    }

    private static ServiceProvider BuildModule(string platformProvider)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:writedb"] = "Host=localhost",
                ["Ticketing:PaymentsService:DefaultPlatformProvider"] = platformProvider
            })
            .Build();

        var services = new ServiceCollection();
        services.AddTicketingModule(configuration);

        return services.BuildServiceProvider();
    }
}
