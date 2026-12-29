namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for water that the user drank. Health Connect only takes a drink whose end is after its start.
/// </summary>
public class HydrationWriteData : HealthWriteRangeData
{
    /// <summary>
    /// Amount of water in liters
    /// </summary>
    public required double Volume { get; init; }
}
