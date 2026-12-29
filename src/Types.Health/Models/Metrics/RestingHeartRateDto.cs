namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents the heart rate of a user at rest
/// </summary>
public class RestingHeartRateDto : HealthMetricBase
{
    /// <summary>
    /// Resting heart rate in beats per minute. Health Connect stores whole numbers.
    /// </summary>
    public required double BeatsPerMinute { get; init; }

    /// <summary>
    /// Unit of measurement (typically "BPM")
    /// </summary>
    public required string Unit { get; init; }
}
