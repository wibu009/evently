using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Modules.Users.Application.Users.ProvisionUser;
using Evently.Modules.Users.Domain.Users;
using Evently.Modules.Users.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Users.IntegrationTests.Users;

/// <summary>People who sign up on the Keycloak page get their account on first API call.</summary>
public class ProvisionUserTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    [Fact]
    public async Task FirstCall_ProvisionsTheAccount_AsAMember()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        IPermissionService permissions = scope.ServiceProvider.GetRequiredService<IPermissionService>();
        string identityId = Guid.NewGuid().ToString();

        Result<PermissionsResponse> first = await permissions.GetUserPermissionsAsync(
            new IdentityClaims(identityId, $"new-{Guid.NewGuid():N}@evently.test", "New", "Fan"));
        Result<PermissionsResponse> second = await permissions.GetUserPermissionsAsync(new IdentityClaims(identityId, null, null, null));

        first.IsSuccess.Should().BeTrue();
        first.Value.Permissions.Should().Contain("carts:add").And.NotContain(PlatformPermissions.Administer);
        second.Value.UserId.Should().Be(first.Value.UserId);
    }

    [Fact]
    public async Task AnEmailBoundToAnotherIdentity_IsNotTakenOver()
    {
        string email = $"owner-{Guid.NewGuid():N}@evently.test";
        (await Sender.Send(new ProvisionUserCommand(Guid.NewGuid().ToString(), email, "Real", "Owner"))).IsSuccess.Should().BeTrue();

        Result other = await Sender.Send(new ProvisionUserCommand(Guid.NewGuid().ToString(), email.ToUpperInvariant(), "Im", "Poster"));

        other.Error.Should().Be(UserErrors.EmailAlreadyBound);
    }
}
