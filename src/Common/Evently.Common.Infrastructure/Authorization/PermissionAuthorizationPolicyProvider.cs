using System.Collections.Concurrent;
using Evently.Common.Application.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Evently.Common.Infrastructure.Authorization;

/// <summary>
/// Resolves "permission", step-up and app policies by name. Built policies are cached in a static
/// <see cref="ConcurrentDictionary{TKey,TValue}"/>: the previous version added them to the shared
/// <see cref="AuthorizationOptions"/> (a plain Dictionary) from concurrent requests, which could corrupt
/// it and make every authorized request fail until the process restarted.
/// </summary>
internal sealed class PermissionAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    private static readonly ConcurrentDictionary<string, AuthorizationPolicy> Policies = new(StringComparer.Ordinal);

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        AuthorizationPolicy? policy = await base.GetPolicyAsync(policyName);

        return policy ?? Policies.GetOrAdd(policyName, Build);
    }

    private static AuthorizationPolicy Build(string policyName)
    {
        if (policyName == StepUpPolicies.SensitiveAction)
        {
            return new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new StepUpRequirement(StepUpPolicies.SensitiveActionLoa))
                .Build();
        }

        if (policyName == StepUpPolicies.RecentSensitiveAction)
        {
            return new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new StepUpRequirement(StepUpPolicies.SensitiveActionLoa, StepUpPolicies.RecentAuthenticationSeconds))
                .Build();
        }

        return AppPolicy(policyName)
               ?? new AuthorizationPolicyBuilder()
                   .AddRequirements(new PermissionRequirement(policyName))
                   .Build();
    }

    private static AuthorizationPolicy? AppPolicy(string policyName) => policyName switch
    {
        AppPolicies.Customer => new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new ClientAppRequirement(ClientApp.Storefront))
            .Build(),

        // Organizers move money and open doors: a second factor is part of every Studio session.
        AppPolicies.Organizer => new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new ClientAppRequirement(ClientApp.Studio))
            .AddRequirements(new StepUpRequirement(StepUpPolicies.SensitiveActionLoa))
            .Build(),

        AppPolicies.PlatformAdmin => new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new ClientAppRequirement(ClientApp.Console))
            .AddRequirements(new StepUpRequirement(StepUpPolicies.SensitiveActionLoa))
            .Build(),

        _ => null
    };
}