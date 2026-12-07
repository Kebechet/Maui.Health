namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// One heart rate value of a heart rate record
/// </summary>
public class HeartRateSample
{
    /// <summary>
    /// When the value was measured
    /// </summary>
    public required DateTimeOffset Timestamp { get; init; }

    /// <summary>
    /// Heart rate value in beats per minute (BPM)
    /// </summary>
    public required double BeatsPerMinute { get; init; }
}
