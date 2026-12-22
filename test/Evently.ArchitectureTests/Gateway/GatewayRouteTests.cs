using System.Runtime.CompilerServices;
using System.Text.Json;
using Evently.ArchitectureTests.Abstractions;
using FluentAssertions;

namespace Evently.ArchitectureTests.Gateway;

/// <summary>
/// The gateway sends everything it does not know to the monolith. A specific route with a higher <c>Order</c> number than that
/// catch-all is never reached: its requests (payments, provider webhooks) end up at the wrong service and answer 404.
/// </summary>
public class GatewayRouteTests : BaseTest
{
    [Fact]
    public void SpecificRoutes_AreNeverHidden_ByTheCatchAllRoute()
    {
        // Arrange
        using var settings = JsonDocument.Parse(File.ReadAllText(SettingsPath()));
        var orders = settings.RootElement
            .GetProperty("ReverseProxy")
            .GetProperty("Routes")
            .EnumerateObject()
            .ToDictionary(
                route => route.Value.GetProperty("Match").GetProperty("Path").GetString()!,
                route => route.Value.TryGetProperty("Order", out JsonElement order) ? order.GetInt32() : 0,
                StringComparer.Ordinal);

        // Act
        int catchAll = orders["{**catch-all}"];

        // Assert
        orders.Should().ContainKey("payments/webhooks/{**catch-all}");
        orders.Where(route => route.Value > catchAll).Should().BeEmpty();
    }

    private static string SettingsPath([CallerFilePath] string testFile = "") =>
        Path.Combine(Path.GetDirectoryName(testFile)!, "..", "..", "..", "src", "API", "Evently.Gateway", "appsettings.Development.json");
}
