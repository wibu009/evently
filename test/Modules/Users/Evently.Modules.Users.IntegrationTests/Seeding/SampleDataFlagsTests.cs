using Evently.Api.Seeding;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace Evently.Modules.Users.IntegrationTests.Seeding;

public sealed class SampleDataFlagsTests
{
    private static IConfiguration Config(bool enabled, bool? staff, bool? ai)
    {
        Dictionary<string, string?> values = new() { ["SampleData:Enabled"] = enabled.ToString() };
        if (staff is not null)
        {
            values["SampleData:StaffAccounts"] = staff.Value.ToString();
        }

        if (ai is not null)
        {
            values["SampleData:AiAgentAccounts"] = ai.Value.ToString();
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void PublicCredentialAccounts_NeverExist_OutsideDevelopment_EvenWhenEveryFlagIsOn(string environmentName)
    {
        var environment = new HostingEnvironment { EnvironmentName = environmentName };
        IConfiguration configuration = Config(true, true, true);

        SampleDataFlags.Enabled(configuration, environment).Should().BeFalse();
        SampleDataFlags.StaffAccounts(configuration, environment).Should().BeFalse();
        SampleDataFlags.AiAgentAccounts(configuration, environment).Should().BeFalse();
    }

    [Fact]
    public void PublicCredentialAccounts_AreOffByDefault_InDevelopment()
    {
        var environment = new HostingEnvironment { EnvironmentName = Environments.Development };
        IConfiguration configuration = Config(true, null, null);

        SampleDataFlags.Enabled(configuration, environment).Should().BeTrue();
        SampleDataFlags.StaffAccounts(configuration, environment).Should().BeFalse();
        SampleDataFlags.AiAgentAccounts(configuration, environment).Should().BeFalse();
    }

    [Fact]
    public void Accounts_NeedTheSampleDataSwitchToo()
    {
        var environment = new HostingEnvironment { EnvironmentName = Environments.Development };
        IConfiguration configuration = Config(false, true, true);

        SampleDataFlags.StaffAccounts(configuration, environment).Should().BeFalse();
        SampleDataFlags.AiAgentAccounts(configuration, environment).Should().BeFalse();
    }

    [Fact]
    public void Accounts_AreCreated_WhenTheLocalProfileOptsIn()
    {
        var environment = new HostingEnvironment { EnvironmentName = Environments.Development };
        IConfiguration configuration = Config(true, true, true);

        SampleDataFlags.StaffAccounts(configuration, environment).Should().BeTrue();
        SampleDataFlags.AiAgentAccounts(configuration, environment).Should().BeTrue();
    }
}
