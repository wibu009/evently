namespace Evently.Modules.Events.Application.Discovery;

public static class DiscoveryCalendar
{
    /// <summary>The viewer's upcoming (or current) Friday 18:00 to Monday 00:00, as UTC.</summary>
    public static (DateTime From, DateTime To) Weekend(DateTime utcNow, int offsetMinutes)
    {
        DateTime local = utcNow.AddMinutes(offsetMinutes);
        int daysToFriday = ((int)DayOfWeek.Friday - (int)local.DayOfWeek + 7) % 7;
        DateTime friday = local.Date.AddDays(local.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? -(((int)local.DayOfWeek + 2) % 7) : daysToFriday);
        DateTime from = friday.AddHours(18);
        DateTime to = friday.AddDays(3);

        return (DateTime.SpecifyKind(from.AddMinutes(-offsetMinutes), DateTimeKind.Utc), DateTime.SpecifyKind(to.AddMinutes(-offsetMinutes), DateTimeKind.Utc));
    }
}
