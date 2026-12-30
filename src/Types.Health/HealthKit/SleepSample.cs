using Kebechet.Types.Health.Enums;

namespace Kebechet.Types.Health.HealthKit;

/// <summary>
/// One sleep sample of HealthKit, for <see cref="SleepSessions"/>
/// </summary>
public sealed class SleepSample
{
    /// <summary>
    /// The sample's UUID
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The app or device that stored the sample
    /// </summary>
    public string? Source { get; init; }

    /// <summary>
    /// The session that Kebechet.Maui.Health wrote the sample for: its metadata <see cref="SleepSessions.SessionIdKey"/>.
    /// Null for a sample of any other origin.
    /// </summary>
    public string? SessionId { get; init; }

    /// <summary>
    /// When it began
    /// </summary>
    public required DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// When it ended
    /// </summary>
    public required DateTimeOffset EndTime { get; init; }

    /// <summary>
    /// <see cref="SleepStageType.Unknown"/> for the time in bed
    /// </summary>
    public required SleepStageType Type { get; init; }
}
