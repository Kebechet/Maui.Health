namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents what the user did on one day, as the rings of Apple's Fitness app show it. Only iOS has it, and no app
/// can write it. Its id is the day, such as "2026-12-30".
/// </summary>
public class ActivityRingsDto : HealthMetricBase
{
    /// <summary>
    /// The day
    /// </summary>
    public required DateOnly Day { get; init; }

    /// <summary>
    /// The Move ring: kilocalories burned by moving. Null for a user whose ring counts <see cref="MoveMinutes"/>.
    /// </summary>
    public double? EnergyBurned { get; init; }

    /// <summary>
    /// The goal of the Move ring in kilocalories. Null for a user whose ring counts <see cref="MoveMinutes"/>.
    /// </summary>
    public double? EnergyBurnedGoal { get; init; }

    /// <summary>
    /// The Move ring of a user, usually a child, whose ring counts minutes. Null for the others.
    /// </summary>
    public double? MoveMinutes { get; init; }

    /// <summary>
    /// The goal of the Move ring in minutes, for a user whose ring counts them
    /// </summary>
    public double? MoveMinutesGoal { get; init; }

    /// <summary>
    /// The Exercise ring, in minutes
    /// </summary>
    public required double ExerciseMinutes { get; init; }

    /// <summary>
    /// The goal of the Exercise ring. Null when the user has none.
    /// </summary>
    public double? ExerciseMinutesGoal { get; init; }

    /// <summary>
    /// The Stand ring: the hours in which the user stood
    /// </summary>
    public required int StandHours { get; init; }

    /// <summary>
    /// The goal of the Stand ring. Null when the user has none.
    /// </summary>
    public int? StandHoursGoal { get; init; }

    /// <summary>
    /// Whether the user paused their rings on that day. Always false before iOS 18.
    /// </summary>
    public bool IsPaused { get; init; }
}
