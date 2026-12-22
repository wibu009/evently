namespace Evently.Common.Presentation.Design;

public static class DesignEnumParser
{
    public static bool TryParseRequired<TEnum>(string? raw, out TEnum parsed)
        where TEnum : struct, Enum
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string trimmed = raw.Trim();
        if (int.TryParse(trimmed, out _))
        {
            return false;
        }

        return Enum.TryParse(trimmed, ignoreCase: true, out parsed) && Enum.IsDefined(parsed);
    }

    public static bool TryParseOptional<TEnum>(string? raw, TEnum defaultWhenMissing, out TEnum parsed)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            parsed = defaultWhenMissing;
            return true;
        }

        return TryParseRequired(raw, out parsed);
    }
}
