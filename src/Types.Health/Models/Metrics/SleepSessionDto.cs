namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents one night or nap.
/// </summary>
/// <remarks>
/// HealthKit has no sessions, only a sample per stage. On iOS the samples of one app or device become a session when
/// at most an hour lies between them, and the session's id is the one of its first sample. The id of any other sample
/// of the session finds the session too.
/// </remarks>
public class SleepSessionDto : HealthMetricBase, IHealthTimeRange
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
    /// The session's title. Always null on iOS.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// The user's notes. Always null on iOS.
    /// </summary>
    public string? Notes { get; init; }

    /// <summary>
    /// The stages, oldest first. They never overlap, but there can be gaps between them. Empty when an Android app
    /// stored only the time of the session.
    /// </summary>
    public required IReadOnlyList<SleepStage> Stages { get; init; }
}
