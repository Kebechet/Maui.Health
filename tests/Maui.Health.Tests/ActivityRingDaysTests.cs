using Kebechet.Types.Health.Models.Metrics;
using Maui.Health.Platforms.iOS.Helpers;
using Xunit;

namespace Maui.Health.Tests;

public class ActivityRingDaysTests
{
    private static readonly TimeZoneInfo _twoHoursEast = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(2), "test", "test");

    [Theory]
    [InlineData("2026-12-30T00:00+02:00", "2026-12-31T00:00+02:00", "2026-12-30", "2026-12-30")]
    [InlineData("2026-12-30T08:00+02:00", "2026-12-30T12:00+02:00", "2026-12-30", "2026-12-30")]
    [InlineData("2026-12-28T23:00+02:00", "2026-12-30T01:00+02:00", "2026-12-28", "2026-12-30")]
    [InlineData("2026-12-29T22:00+00:00", "2026-12-30T22:00+00:00", "2026-12-30", "2026-12-30")]
    public void FromTimeRange_GivesTheDaysThatItTouchesInTheTimeZone(string start, string end, string first, string last)
    {
        var timeRange = HealthTimeRange.FromDateTimeOffset(DateTimeOffset.Parse(start), DateTimeOffset.Parse(end));

        var days = ActivityRingDays.FromTimeRange(timeRange, _twoHoursEast);

        Assert.Equal((DateOnly.Parse(first), DateOnly.Parse(last)), days);
    }

    [Fact]
    public void FromId_IdOfADay_GivesTheDay()
    {
        var day = new DateOnly(2026, 1, 9);

        var id = ActivityRingDays.ToId(day);

        Assert.Equal("2026-01-09", id);
        Assert.Equal(day, ActivityRingDays.FromId(id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("9.1.2026")]
    [InlineData("2026-02-30")]
    [InlineData("0f8fad5b-d9cb-469f-a165-70867728950e")]
    public void FromId_AnythingElse_GivesNull(string id)
    {
        Assert.Null(ActivityRingDays.FromId(id));
    }
}
