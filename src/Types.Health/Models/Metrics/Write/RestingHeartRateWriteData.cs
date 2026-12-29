namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for resting heart rate data
/// </summary>
public class RestingHeartRateWriteData : HealthWriteData
{
    /// <summary>
    /// Resting heart rate in beats per minute. Health Connect stores it rounded to a whole number.
    /// </summary>
    public required double BeatsPerMinute { get; init; }
}
