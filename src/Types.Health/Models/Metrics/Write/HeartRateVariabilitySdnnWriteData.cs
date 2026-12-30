namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for heart rate variability as SDNN. Only iOS has it.
/// </summary>
public class HeartRateVariabilitySdnnWriteData : HealthWriteData
{
    /// <summary>
    /// Heart rate variability in milliseconds
    /// </summary>
    public required double Milliseconds { get; init; }
}
