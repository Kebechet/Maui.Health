namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents water that the user drank
/// </summary>
public class HydrationDto : HealthMetricBase, IHealthTimeRange
{
    /// <summary>
    /// Amount of water in liters
    /// </summary>
    public required double Volume { get; init; }

    /// <summary>
    /// Unit of measurement (typically "L")
    /// </summary>
    public required string Unit { get; init; }

    /// <summary>
    /// When the user started to drink
    /// </summary>
    public required DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// When the user stopped drinking
    /// </summary>
    public required DateTimeOffset EndTime { get; init; }
}
