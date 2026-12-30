using Kebechet.Types.Health.Enums;

namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// One part of a sleep session
/// </summary>
public class SleepStage
{
    /// <summary>
    /// When the stage began
    /// </summary>
    public required DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// When the stage ended
    /// </summary>
    public required DateTimeOffset EndTime { get; init; }

    /// <summary>
    /// What the user did
    /// </summary>
    public required SleepStageType Type { get; init; }
}
