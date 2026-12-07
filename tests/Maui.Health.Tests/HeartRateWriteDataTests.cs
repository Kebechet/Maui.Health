using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;
using Xunit;

namespace Maui.Health.Tests;

public class HeartRateWriteDataTests
{
    private static readonly DateTimeOffset _tenOClock = new(2026, 12, 7, 10, 0, 0, TimeSpan.FromHours(1));

    private static readonly HeartRateSample[] _unorderedSamples =
    [
        new() { Timestamp = _tenOClock.AddSeconds(5), BeatsPerMinute = 124 },
        new() { Timestamp = _tenOClock, BeatsPerMinute = 120 },
        new() { Timestamp = _tenOClock.AddSeconds(10), BeatsPerMinute = 131 },
    ];

    [Fact]
    public void StartTime_UnorderedSamples_IsTheEarliestTimestamp()
    {
        // Arrange
        var writeData = new HeartRateWriteData { Samples = _unorderedSamples };

        // Act
        var startTime = writeData.StartTime;

        // Assert
        Assert.Equal(_tenOClock, startTime);
    }

    [Fact]
    public void EndTime_UnorderedSamples_IsTheLatestTimestamp()
    {
        // Arrange
        var writeData = new HeartRateWriteData { Samples = _unorderedSamples };

        // Act
        var endTime = writeData.EndTime;

        // Assert
        Assert.Equal(_tenOClock.AddSeconds(10), endTime);
    }

    [Fact]
    public void Samples_Empty_Throws()
    {
        // Arrange
        IReadOnlyList<HeartRateSample> noSamples = [];

        // Act
        var exception = Record.Exception(() => new HeartRateWriteData { Samples = noSamples });

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }
}
