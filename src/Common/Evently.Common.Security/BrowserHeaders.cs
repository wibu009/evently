namespace Evently.Common.Security;

/// <summary>
/// Response headers a front end on another origin may read. Without <c>WWW-Authenticate</c> the browser hides the step-up
/// challenge, and a demand for a fresh second factor looks like an expired session.
/// </summary>
public static class BrowserHeaders
{
    public static readonly string[] Exposed = ["WWW-Authenticate", "Content-Disposition", "Retry-After"];
}
