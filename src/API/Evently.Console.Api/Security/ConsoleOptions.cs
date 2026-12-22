namespace Evently.Console.Api.Security;

/// <summary>Bound from <c>Console</c>, validated at startup (<see cref="ConsoleOptionsValidator"/>).</summary>
internal sealed class ConsoleOptions
{
    public const string SectionName = "Console";

    /// <summary>
    /// CIDR ranges that may reach this host (office, VPN). An empty list refuses everyone: the staff API is never open to
    /// the internet by default.
    /// </summary>
    public IReadOnlyList<string> AllowedNetworks { get; init; } = [];

    /// <summary>Browser origins of the Console web app.</summary>
    public IReadOnlyList<string> AllowedOrigins { get; init; } = [];

    public DataProtectionOptions DataProtection { get; init; } = new();
}

/// <summary>What a member of staff, or whoever stole their account, can take out of the platform.</summary>
internal sealed class DataProtectionOptions
{
    /// <summary>Single records one member of staff may see in full per 24 hours.</summary>
    public int DailyReveals { get; init; } = 30;

    /// <summary>Files with personal data one member of staff may download per 24 hours.</summary>
    public int DailyExports { get; init; } = 5;

    /// <summary>Attempts above a quota within 24 hours that lock the account.</summary>
    public int DeniedAttemptsBeforeLock { get; init; } = 3;

    /// <summary>
    /// An export needs the approval of a second member of staff. Turning it off is for a team of one, and gives up the
    /// protection that holds even when an administrator account has been taken over.
    /// </summary>
    public bool ExportApprovalRequired { get; init; } = true;

    /// <summary>How long a request waits for a decision, and then how long an approval can be used.</summary>
    public int ApprovalLifetimeMinutes { get; init; } = 60;

    /// <summary>Mailbox told about exports, approvals and locks. It must not be the mailbox of a Console account.</summary>
    public string AlertEmail { get; init; } = string.Empty;
}
