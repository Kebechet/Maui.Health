using Kebechet.Types.Health.Enums;

namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for time that the user spent on mindfulness, such as a meditation. HealthKit stores only when it was.
/// </summary>
public class MindfulnessSessionWriteData : HealthWriteRangeData
{
    /// <summary>
    /// What the user did. Not stored on iOS.
    /// </summary>
    public MindfulnessSessionType? SessionType { get; init; }

    /// <summary>
    /// The session's title. Not stored on iOS.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// The user's notes. Not stored on iOS.
    /// </summary>
    public string? Notes { get; init; }
}
