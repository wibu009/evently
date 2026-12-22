namespace Evently.Common.Application.Privacy;

/// <summary>
/// Shortened personal data for staff screens: enough to recognise a value someone reads out, useless to whoever copies the
/// screen. The masked text never tells the length of what is hidden.
/// </summary>
public static class PersonalDataMask
{
    private const string Hidden = "•••";

    /// <summary><c>jane.doe@example.com</c> becomes <c>j•••@e•••.com</c>.</summary>
    public static string? Email(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        int at = email.LastIndexOf('@');
        if (at <= 0 || at == email.Length - 1)
        {
            return Hidden;
        }

        string domain = email[(at + 1)..];
        int dot = domain.LastIndexOf('.');
        string maskedDomain = dot > 0 ? $"{domain[0]}{Hidden}{domain[dot..]}" : Hidden;

        return $"{email[0]}{Hidden}@{maskedDomain}";
    }

    /// <summary>Tax ids and similar references: only the last two characters stay, and only when enough remains hidden.</summary>
    public static string? Reference(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();

        return trimmed.Length >= 6 ? $"{Hidden}{trimmed[^2..]}" : Hidden;
    }

    /// <summary>Free text such as an address: hidden completely.</summary>
    public static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : Hidden;
}
