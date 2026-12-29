namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for oxygen saturation data
/// </summary>
public class OxygenSaturationWriteData : HealthWriteData
{
    /// <summary>
    /// Oxygen saturation (0-100)
    /// </summary>
    public required double Percentage { get; init; }
}
