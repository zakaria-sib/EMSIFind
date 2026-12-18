namespace EmsiFind.Infrastructure;

/// <summary>
/// Calendar "today" for the campus. Timestamps (CreatedAt) are stored in UTC, but the date an item
/// was lost or found is a calendar date in Morocco time.
/// </summary>
public static class AppDate
{
    private static readonly TimeZoneInfo CampusTimeZone = FindCampusTimeZone();

    public static DateOnly Today() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, CampusTimeZone));

    private static TimeZoneInfo FindCampusTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Casablanca");
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Local;
        }
    }
}
