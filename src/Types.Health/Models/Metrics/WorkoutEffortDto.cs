namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents how hard the user found a workout. Only iOS 18 and later has it.
/// </summary>
public class WorkoutEffortDto : HealthMetricBase, IHealthTimeRange
{
    /// <summary>
    /// From 1 for easy to 10 for all out
    /// </summary>
    public required double Score { get; init; }

    /// <summary>
    /// When the workout began, for a score that this library wrote
    /// </summary>
    public required DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// When the workout ended, for a score that this library wrote
    /// </summary>
    public required DateTimeOffset EndTime { get; init; }
}
