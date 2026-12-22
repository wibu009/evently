namespace Evently.Api.Seeding;

/// <summary>
/// Which development accounts the seeder may create. The demo credentials are public (they are in the repository), so every
/// flag needs the Development environment <b>and</b> an explicit opt-in that only the local run profiles set. A demo,
/// staging or production host leaves them off, which is the default.
/// </summary>
internal static class SampleDataFlags
{
    /// <summary>Sample users, organizations and events (<c>SampleData:Enabled</c>).</summary>
    public static bool Enabled(IConfiguration configuration, IHostEnvironment environment)
        => environment.IsDevelopment() && configuration.GetValue("SampleData:Enabled", false);

    /// <summary>The demo Evently staff account that can sign in to Console (<c>SampleData:StaffAccounts</c>).</summary>
    public static bool StaffAccounts(IConfiguration configuration, IHostEnvironment environment)
        => Enabled(configuration, environment) && configuration.GetValue("SampleData:StaffAccounts", false);

    /// <summary>The accounts dedicated to AI agents (<c>SampleData:AiAgentAccounts</c>).</summary>
    public static bool AiAgentAccounts(IConfiguration configuration, IHostEnvironment environment)
        => Enabled(configuration, environment) && configuration.GetValue("SampleData:AiAgentAccounts", false);
}
