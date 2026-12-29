namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents how much oxygen the blood carries (SpO2)
/// </summary>
public class OxygenSaturationDto : HealthMetricBase
{
    /// <summary>
    /// Oxygen saturation (0-100)
    /// </summary>
    public required double Percentage { get; init; }

    /// <summary>
    /// Unit of measurement (typically "%")
    /// </summary>
    public required string Unit { get; init; }
}
