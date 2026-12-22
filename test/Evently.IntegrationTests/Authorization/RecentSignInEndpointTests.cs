using Evently.Common.Application.Authorization;
using Evently.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.IntegrationTests.Authorization;

/// <summary>What a stolen organizer session must not be able to do without the second factor of the last minutes.</summary>
[Collection(nameof(DistributedIntegrationTestCollection))]
public class RecentSignInEndpointTests(DistributedIntegrationTestFixture fixture) : DistributedIntegrationTest(fixture)
{
    private readonly DistributedIntegrationTestFixture _fixture = fixture;

    [Theory]
    [InlineData("Cancel Event")]
    [InlineData("Change Ticket Type Price")]
    [InlineData("Reveal Buyer Email")]
    public void SensitiveOrganizerActions_NeedARecentSignIn(string endpointName)
    {
        IEnumerable<Endpoint> endpoints = new[] { _fixture.EventlyFactory.Services, _fixture.TicketingFactory.Services }
            .SelectMany(s => s.GetRequiredService<EndpointDataSource>().Endpoints);

        Endpoint endpoint = endpoints.Single(e => e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == endpointName);

        endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(a => a.Policy).Should()
            .Contain([AppPolicies.Organizer, StepUpPolicies.RecentSensitiveAction]);
    }
}
