using Kebechet.Types.Health.Enums;

namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents time that the user spent on mindfulness, such as a meditation. HealthKit stores only when it was.
/// </summary>
public class MindfulnessSessionDto : HealthMetricBase, IHealthTimeRange
{
    /// <summary>
    /// When the session began
    /// </summary>
    public required DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// When the session ended
    /// </summary>
    public required DateTimeOffset EndTime { get; init; }

    /// <summary>
    /// What the user did, or null when it is not known. Always null on iOS.
    /// </summary>
    public MindfulnessSessionType? SessionType { get; init; }

    /// <summary>
    /// The session's title. Always null on iOS.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// The user's notes. Always null on iOS.
    /// </summary>
    public string? Notes { get; init; }
}
