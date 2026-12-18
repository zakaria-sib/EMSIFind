using System.Globalization;

namespace EmsiFind.Infrastructure;

/// <summary>
/// Campus time (Morocco, "Africa/Casablanca"). Timestamps such as CreatedAt are STORED in UTC
/// and only converted here for display. The date an item was lost or found is a calendar date.
/// </summary>
public static class AppDate
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public static readonly TimeZoneInfo CampusTimeZone = FindCampusTimeZone();

    /// <summary>Today's date on campus.</summary>
    public static DateOnly Today() => DateOnly.FromDateTime(ToCampusTime(DateTime.UtcNow));

    /// <summary>Converts a UTC timestamp (as read from the database) to Moroccan time.</summary>
    public static DateTime ToCampusTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), CampusTimeZone);

    /// <summary>A UTC timestamp shown in Moroccan time, e.g. "18/12/2026 à 09:30".</summary>
    public static string FormatDateTime(DateTime utc) =>
        ToCampusTime(utc).ToString("dd/MM/yyyy 'à' HH:mm", French);

    /// <summary>A calendar date, e.g. "18/12/2026".</summary>
    public static string FormatDate(DateOnly date) => date.ToString("dd/MM/yyyy", French);

    private static TimeZoneInfo FindCampusTimeZone()
    {
        try
        {
            // IANA id; on Windows .NET maps it to "Morocco Standard Time".
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Casablanca");
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Local;
        }
    }
}
