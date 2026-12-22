using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authorization;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Evently.Common.Infrastructure.UnitTests.Authorization;

public sealed class PermissionAuthorizationPolicyProviderTests
{
    [Fact]
    public async Task ResolvesPolicies_FromManyConcurrentRequests_WithoutCorruptingState()
    {
        // Regression: policies used to be added to the shared AuthorizationOptions dictionary from
        // concurrent requests, which corrupted it and made every authorized request fail afterwards.
        var provider = new PermissionAuthorizationPolicyProvider(Options.Create(new AuthorizationOptions()));
        string[] names = [AppPolicies.Customer, AppPolicies.Organizer, AppPolicies.PlatformAdmin, StepUpPolicies.SensitiveAction, StepUpPolicies.RecentSensitiveAction, "carts:add", "orders:read", "tickets:read"];

        Func<Task> burst = () => Task.WhenAll(Enumerable.Range(0, 2_000).Select(i =>
            Task.Run(() => provider.GetPolicyAsync($"{names[i % names.Length]}{(i % 3 == 0 ? $"-{i}" : string.Empty)}"))));

        await burst.Should().NotThrowAsync();
        (await provider.GetPolicyAsync(AppPolicies.Organizer)).Should().NotBeNull();
    }

    [Fact]
    public async Task ReturnsTheSameInstance_ForTheSamePolicyName()
    {
        var provider = new PermissionAuthorizationPolicyProvider(Options.Create(new AuthorizationOptions()));

        AuthorizationPolicy? first = await provider.GetPolicyAsync("payments:read");
        AuthorizationPolicy? second = await provider.GetPolicyAsync("payments:read");

        second.Should().BeSameAs(first);
    }
}
