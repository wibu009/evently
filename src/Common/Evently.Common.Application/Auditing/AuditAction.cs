namespace Evently.Common.Application.Auditing;

public static class AuditAction
{
    /// <summary><c>PublishEventCommand</c> becomes <c>PublishEvent</c>.</summary>
    public static string Of(object request)
    {
        string name = request.GetType().Name;

        foreach (string suffix in (string[])["Command", "Query"])
        {
            if (name.EndsWith(suffix, StringComparison.Ordinal))
            {
                return name[..^suffix.Length];
            }
        }

        return name;
    }
}
