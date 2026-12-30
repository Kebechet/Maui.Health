namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for how hard the user found a workout. Another one of the app for the same workout replaces it.
/// Only iOS 18 and later has it.
/// </summary>
public class WorkoutEffortWriteData : IHealthWritable
{
    /// <summary>
    /// The <see cref="HealthMetricBase.Id"/> of the <see cref="WorkoutDto"/>
    /// </summary>
    public required string WorkoutId { get; init; }

    /// <summary>
    /// From 1 for easy to 10 for all out
    /// </summary>
    public required int Score { get; init; }
}
