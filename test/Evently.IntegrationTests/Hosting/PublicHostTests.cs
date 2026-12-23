using System.Net;
using System.Text.Json;
using Evently.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace Evently.IntegrationTests.Hosting;

/// <summary>What the public hosts promise whatever framework version they run on.</summary>
[Collection(nameof(DistributedIntegrationTestCollection))]
public class PublicHostTests(DistributedIntegrationTestFixture fixture) : DistributedIntegrationTest(fixture)
{
    private readonly DistributedIntegrationTestFixture _fixture = fixture;

    private HttpClient[] Clients() => [_fixture.EventlyFactory.CreateClient(), _fixture.TicketingFactory.CreateClient()];

    [Fact]
    public async Task OnlyTheFrontEnds_MayReadAnswersFromABrowser_InDevelopmentToo()
    {
        foreach (HttpClient client in Clients())
        {
            (await AllowedOriginAsync(client, "http://localhost:3001")).Should().Be("http://localhost:3001");
            (await AllowedOriginAsync(client, "https://attacker.example.test")).Should().BeNull();
        }
    }

    [Fact]
    public async Task EveryBackgroundJob_IsScheduledWithItsConfiguredInterval()
    {
        Dictionary<string, TimeSpan> jobs = [];
        foreach (IServiceProvider services in new[] { _fixture.EventlyFactory.Services, _fixture.TicketingFactory.Services })
        {
            IScheduler scheduler = await services.GetRequiredService<ISchedulerFactory>().GetScheduler();
            foreach (TriggerKey key in await scheduler.GetTriggerKeys(GroupMatcher<TriggerKey>.AnyGroup()))
            {
                var trigger = (ISimpleTrigger)(await scheduler.GetTrigger(key))!;
                trigger.RepeatCount.Should().Be(-1, "the job has to keep running");
                jobs.Add(trigger.JobKey.Name, trigger.RepeatInterval);
            }
        }

        // Outbox and inbox of five modules, plus owner exits, unpaid orders and expired transfers.
        jobs.Should().HaveCount(13);
        jobs.Where(j => j.Key.EndsWith("boxJob", StringComparison.Ordinal)).Should().HaveCount(10)
            .And.OnlyContain(j => j.Value == TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ApiDocument_DescribesTheBearerScheme_AndKeepsRequestsApart()
    {
        foreach (HttpClient client in Clients())
        {
            HttpResponseMessage response = await client.GetAsync(new Uri("openapi/v1.json", UriKind.Relative));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            JsonElement components = document.RootElement.GetProperty("components");
            components.GetProperty("securitySchemes").TryGetProperty("Bearer", out _).Should().BeTrue();
            document.RootElement.GetProperty("security")[0].TryGetProperty("Bearer", out _).Should().BeTrue();

            string[] schemas = [.. components.GetProperty("schemas").EnumerateObject().Select(s => s.Name)];
            schemas.Should().Contain(n => n.EndsWith("Request", StringComparison.Ordinal));
            schemas.Should().NotContain(n => n == "Request" || n == "Request2", "each request is named after its endpoint");
        }
    }

    private static async Task<string?> AllowedOriginAsync(HttpClient client, string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "openapi/v1.json");
        request.Headers.Add("Origin", origin);

        HttpResponseMessage response = await client.SendAsync(request);

        return response.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? values) ? values.Single() : null;
    }
}
