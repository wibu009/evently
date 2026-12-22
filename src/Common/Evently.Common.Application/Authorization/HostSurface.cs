namespace Evently.Common.Application.Authorization;

/// <summary>
/// Which side of the platform a process serves. A process is exactly one of them: the hosts the public reaches never
/// serve a staff endpoint, and the staff host never serves (or accepts tokens of) the marketplace.
/// </summary>
public enum HostSurface
{
    /// <summary>Storefront and Studio: trusts the marketplace realm. The default, so a host never becomes the staff host by accident.</summary>
    Marketplace = 0,

    /// <summary>Console: Evently staff only, trusts the staff realm and nothing else.</summary>
    Console = 1
}

/// <summary>The surface of the running host, for the components that enforce the separation.</summary>
public sealed record HostIdentity(HostSurface Surface)
{
    public bool IsConsole => Surface == HostSurface.Console;
}
