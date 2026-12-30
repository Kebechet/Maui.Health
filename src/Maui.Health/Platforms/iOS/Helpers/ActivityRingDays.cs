using System.Globalization;
using Kebechet.Types.Health.Models.Metrics;

namespace Maui.Health.Platforms.iOS.Helpers;

/// <summary>
/// HealthKit has the rings per day and not per time. Touches no HealthKit API, so the tests link it as source.
/// </summary>
internal static class ActivityRingDays
{
    private const string _idFormat = "yyyy-MM-dd";

    /// <returns>
    /// The days that the time range touches. One that ends at midnight doesn't touch the day that begins then.
    /// </returns>
    internal static (DateOnly First, DateOnly Last) FromTimeRange(HealthTimeRange timeRange, TimeZoneInfo timeZone)
    {
        var first = ToDay(timeRange.StartTime, timeZone);
        var last = ToDay(timeRange.EndTime.AddTicks(-1), timeZone);

        return (first, last < first ? first : last);
    }

    internal static string ToId(DateOnly day)
    {
        return day.ToString(_idFormat, CultureInfo.InvariantCulture);
    }

    /// <returns>The day, or null for an id that isn't one of a day.</returns>
    internal static DateOnly? FromId(string id)
    {
        return DateOnly.TryParseExact(id, _idFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
    }

    private static DateOnly ToDay(DateTimeOffset time, TimeZoneInfo timeZone)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, timeZone).DateTime);
    }
}
