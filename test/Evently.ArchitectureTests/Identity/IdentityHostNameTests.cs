using System.Runtime.CompilerServices;
using Evently.ArchitectureTests.Abstractions;
using FluentAssertions;

namespace Evently.ArchitectureTests.Identity;

/// <summary>
/// The APIs reach Keycloak by its container name. Unless its public address is fixed, Keycloak puts that name in the links of
/// the emails they ask for, and a customer who locked a stolen account cannot open the link that gives it back.
/// </summary>
public class IdentityHostNameTests : BaseTest
{
    [Theory]
    [InlineData("docker-compose.yml")]
    [InlineData("src/Aspire/Evently.AppHost/Program.cs")]
    public void LocalStack_FixesThePublicAddress_OfTheIdentityProvider(string file)
    {
        // Act
        string stack = File.ReadAllText(Path.Combine(RepositoryRoot(), file));

        // Assert
        stack.Should().MatchRegex("KC_HOSTNAME\\W+http://localhost:18080");
        stack.Should().MatchRegex("KC_HOSTNAME_BACKCHANNEL_DYNAMIC\\W+true");
    }

    private static string RepositoryRoot([CallerFilePath] string testFile = "") =>
        Path.Combine(Path.GetDirectoryName(testFile)!, "..", "..", "..");
}
