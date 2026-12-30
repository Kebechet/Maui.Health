namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for one night or nap. HealthKit gets a sample for the time in bed and one per stage.
/// </summary>
public class SleepSessionWriteData : HealthWriteRangeData
{
    /// <summary>
    /// The session's title. Not stored on iOS.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// The user's notes. Not stored on iOS.
    /// </summary>
    public string? Notes { get; init; }

    /// <summary>
    /// The stages, which have to lie within the session and must not overlap. Gaps are allowed. Leave it empty when
    /// only the time of the session is known.
    /// </summary>
    public IReadOnlyList<SleepStage> Stages { get; init; } = [];
}
