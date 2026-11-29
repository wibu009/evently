using System.Globalization;
using System.Text;

namespace Evently.Common.Application.Pagination;

/// <summary>
/// Opaque keyset cursor: the sort key (<see cref="At"/>) and tie-breaker (<see cref="Id"/>) of the last
/// row returned. Unlike OFFSET it stays correct and fast while new rows are inserted.
/// </summary>
public sealed record KeysetCursor(DateTime At, Guid Id)
{
    public static string Encode(DateTime at, Guid id) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{at.Ticks.ToString(CultureInfo.InvariantCulture)}:{id:N}"))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static KeysetCursor? Decode(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor) || cursor.Length > 100)
        {
            return null;
        }

        try
        {
            string padded = cursor.Replace('-', '+').Replace('_', '/');
            padded += new string('=', (4 - (padded.Length % 4)) % 4);
            string[] parts = Encoding.UTF8.GetString(Convert.FromBase64String(padded)).Split(':');

            return parts.Length == 2
                   && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out long ticks)
                   && Guid.TryParseExact(parts[1], "N", out Guid id)
                ? new KeysetCursor(new DateTime(ticks, DateTimeKind.Utc), id)
                : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
