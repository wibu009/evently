using System.Net;
using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Evently.Common.Security.UnitTests;

public class ClientKeyAndPenaltyBoxTests
{
    [Fact]
    public void Ipv4MappedAddresses_CountAsTheirIpv4Address()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("::ffff:203.0.113.5");

        ClientKey.Resolve(context).Should().Be("ip:203.0.113.5");
    }

    [Fact]
    public void UnknownAddress_SharesOneBucket_InsteadOfBypassingTheLimit()
    {
        ClientKey.Resolve(new DefaultHttpContext()).Should().Be("ip:unknown");
    }

    [Fact]
    public void SignedInUser_IsKeyedBySubject_AndAnonymousByAddress()
    {
        var anonymous = new DefaultHttpContext();
        anonymous.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.6");
        var signedIn = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "abc")], "test"))
        };
        signedIn.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.6");

        ClientKey.ResolveUserOrClient(anonymous).Should().Be("ip:203.0.113.6");
        ClientKey.ResolveUserOrClient(signedIn).Should().Be("user:abc");
    }

    [Fact]
    public void LogLabel_DoesNotRevealTheAddress()
    {
        string label = ClientKey.Label("ip:203.0.113.6");

        label.Should().HaveLength(10).And.NotContain("203");
    }

    [Fact]
    public void PenaltyBox_StaysBounded_WhenAddressesRotate()
    {
        // An attacker rotating through addresses must not be able to grow the tracker without limit.
        IOptions<AbuseProtectionOptions> options = Options.Create(new AbuseProtectionOptions
        {
            Penalty = new PenaltyOptions { RejectionsToBlock = 5, MaxTrackedClients = 100 }
        });
        var box = new PenaltyBox(options, TimeProvider.System, NullLogger<PenaltyBox>.Instance);

        for (int i = 0; i < 10_000; i++)
        {
            box.RecordRejection($"ip:198.51.{i / 250}.{i % 250}");
        }

        box.TrackedClients.Should().BeLessThanOrEqualTo(100);
    }

    [Fact]
    public void PenaltyBox_BlockDoubles_AndIsCapped()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero));
        IOptions<AbuseProtectionOptions> options = Options.Create(new AbuseProtectionOptions
        {
            Penalty = new PenaltyOptions { RejectionsToBlock = 1, BlockSeconds = 60, MaxBlockSeconds = 200, StrikeMemorySeconds = 3600 }
        });
        var box = new PenaltyBox(options, clock, NullLogger<PenaltyBox>.Instance);
        const string key = "ip:203.0.113.9";
        var observed = new List<int>();

        for (int strike = 0; strike < 4; strike++)
        {
            box.RecordRejection(key);
            box.TryGetBlock(key, out TimeSpan left).Should().BeTrue();
            observed.Add((int)Math.Round(left.TotalSeconds));
            clock.Advance(left + TimeSpan.FromSeconds(1));
            box.TryGetBlock(key, out _).Should().BeFalse();
        }

        observed.Should().Equal(60, 120, 200, 200);
    }
}
