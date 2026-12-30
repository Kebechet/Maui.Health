namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for heart rate variability as RMSSD. Only Android has it.
/// </summary>
public class HeartRateVariabilityRmssdWriteData : HealthWriteData
{
    /// <summary>
    /// Heart rate variability in milliseconds. Health Connect takes 1 to 200.
    /// </summary>
    public required double Milliseconds { get; init; }
}
