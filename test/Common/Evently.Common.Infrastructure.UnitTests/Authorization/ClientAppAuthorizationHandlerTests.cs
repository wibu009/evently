using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authentication;
using Evently.Common.Infrastructure.Authorization;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;

namespace Evently.Common.Infrastructure.UnitTests.Authorization;

public sealed class ClientAppAuthorizationHandlerTests
{
    private static ClaimsPrincipal User(string? azp, bool staff = false)
    {
        List<Claim> claims = [];
        if (azp is not null)
        {
            claims.Add(new Claim("azp", azp));
        }

        if (staff)
        {
            claims.Add(new Claim(CustomClaims.Permission, PlatformPermissions.Administer));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "oidc"));
    }

    private static IConfiguration Configuration(bool enforced = true) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:EnforceClientApps"] = enforced.ToString(),
                ["Authentication:AuthorizedParty"] = AppClients.Storefront
            })
            .Build();

    private static async Task<bool> AllowsAsync(ClientApp app, ClaimsPrincipal user, IConfiguration? configuration = null, HostSurface? host = null)
    {
        var requirement = new ClientAppRequirement(app);
        HostSurface surface = host ?? (app == ClientApp.Console ? HostSurface.Console : HostSurface.Marketplace);
        var context = new AuthorizationHandlerContext([requirement], user, resource: null);

        await new ClientAppAuthorizationHandler(configuration ?? Configuration(), new HostIdentity(surface)).HandleAsync(context);

        return context.HasSucceeded;
    }

    [Theory]
    [InlineData(ClientApp.Storefront, AppClients.Storefront)]
    [InlineData(ClientApp.Studio, AppClients.Studio)]
    public async Task Allows_Customers_AndOrganizers_FromTheirOwnApp(ClientApp app, string azp)
    {
        (await AllowsAsync(app, User(azp))).Should().BeTrue();
    }

    [Theory]
    [InlineData(ClientApp.Storefront, AppClients.Studio)]
    [InlineData(ClientApp.Storefront, AppClients.Console)]
    [InlineData(ClientApp.Studio, AppClients.Storefront)]
    [InlineData(ClientApp.Studio, AppClients.Console)]
    [InlineData(ClientApp.Console, AppClients.Storefront)]
    [InlineData(ClientApp.Console, AppClients.Studio)]
    [InlineData(ClientApp.Storefront, null)]
    public async Task Refuses_TokensOfAnotherApp(ClientApp app, string? azp)
    {
        (await AllowsAsync(app, User(azp, staff: app == ClientApp.Console))).Should().BeFalse();
    }

    [Theory]
    [InlineData(ClientApp.Storefront, AppClients.Storefront)]
    [InlineData(ClientApp.Studio, AppClients.Studio)]
    public async Task Refuses_PlatformStaff_OutsideTheConsole(ClientApp app, string azp)
    {
        // A staff account can neither buy nor run events, even with a token of the right app.
        (await AllowsAsync(app, User(azp, staff: true))).Should().BeFalse();
    }

    [Fact]
    public async Task Console_IsForStaffOnly()
    {
        (await AllowsAsync(ClientApp.Console, User(AppClients.Console, staff: true))).Should().BeTrue();
        (await AllowsAsync(ClientApp.Console, User(AppClients.Console, staff: false))).Should().BeFalse();
    }

    [Fact]
    public async Task AnEndpointOnTheWrongHost_StaysClosed()
    {
        (await AllowsAsync(ClientApp.Console, User(AppClients.Console, staff: true), host: HostSurface.Marketplace)).Should().BeFalse();
        (await AllowsAsync(ClientApp.Studio, User(AppClients.Studio), host: HostSurface.Console)).Should().BeFalse();
        (await AllowsAsync(ClientApp.Storefront, User(AppClients.Storefront), host: HostSurface.Console)).Should().BeFalse();
    }

    [Fact]
    public async Task TheConsoleHost_IgnoresTheRelaxedClientCheck()
    {
        (await AllowsAsync(ClientApp.Console, User(AppClients.Studio, staff: true), Configuration(enforced: false))).Should().BeFalse();
    }

    [Fact]
    public async Task RelaxingTheClientCheck_KeepsTheStaffRule()
    {
        IConfiguration relaxed = Configuration(enforced: false);

        (await AllowsAsync(ClientApp.Studio, User(AppClients.Storefront), relaxed)).Should().BeTrue();
        (await AllowsAsync(ClientApp.Storefront, User(AppClients.Storefront, staff: true), relaxed)).Should().BeFalse();
        (await AllowsAsync(ClientApp.Console, User(AppClients.Storefront), relaxed)).Should().BeFalse();
    }
}
