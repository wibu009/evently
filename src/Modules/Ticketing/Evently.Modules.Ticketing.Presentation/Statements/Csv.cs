using System.Globalization;
using System.Text;

namespace Evently.Modules.Ticketing.Presentation.Statements;

/// <summary>
/// RFC 4180 CSV that opens cleanly in Excel, Google Sheets and accounting tools: UTF-8 with BOM, invariant numbers,
/// ISO-8601 UTC timestamps. Text cells that start with = + - @ (or tab/CR) are prefixed with an apostrophe so a
/// crafted event or company name can't run as a spreadsheet formula (CSV injection).
/// </summary>
internal static class Csv
{
    public static byte[] Write(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> rows)
    {
        var builder = new StringBuilder();
        AppendRow(builder, headers);
        foreach (IReadOnlyList<object?> row in rows)
        {
            AppendRow(builder, row);
        }

        byte[] preamble = Encoding.UTF8.GetPreamble();
        byte[] body = Encoding.UTF8.GetBytes(builder.ToString());

        return [.. preamble, .. body];
    }

    private static void AppendRow(StringBuilder builder, IEnumerable<object?> cells)
    {
        bool first = true;
        foreach (object? cell in cells)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            builder.Append(Escape(Format(cell)));
        }

        builder.Append("\r\n");
    }

    private static string Format(object? cell) =>
        cell switch
        {
            null => string.Empty,
            DateTime dateTime => dateTime.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            decimal number => number.ToString("0.##", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            string text => Neutralize(text),
            _ => Neutralize(cell.ToString() ?? string.Empty)
        };

    private static string Neutralize(string text) =>
        text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + text : text;

    private static string Escape(string value) =>
        value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : value;
}
