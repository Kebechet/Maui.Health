namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents how much the time between two heartbeats varies, as SDNN: the standard deviation.
/// Only iOS has it. It is another statistic than <see cref="HeartRateVariabilityRmssdDto"/> of Android, so the values of the two
/// can't be compared or converted.
/// </summary>
public class HeartRateVariabilitySdnnDto : HealthMetricBase
{
    /// <summary>
    /// Heart rate variability in milliseconds
    /// </summary>
    public required double Milliseconds { get; init; }

    /// <summary>
    /// Unit of measurement (typically "ms")
    /// </summary>
    public required string Unit { get; init; }
}
