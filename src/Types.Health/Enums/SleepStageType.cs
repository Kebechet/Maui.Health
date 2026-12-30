namespace Kebechet.Types.Health.Enums;

/// <summary>
/// What a sleeping user did in a part of the night.
/// Android: https://developer.android.com/reference/kotlin/androidx/health/connect/client/records/SleepSessionRecord
/// iOS: https://developer.apple.com/documentation/healthkit/hkcategoryvaluesleepanalysis
/// </summary>
public enum SleepStageType
{
    /// <summary>
    /// It is not known whether the user slept. On iOS this is the time in bed that no other stage covers.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Awake
    /// </summary>
    Awake = 1,

    /// <summary>
    /// Awake, and known to be in bed. Stored as <see cref="Awake"/> on iOS.
    /// </summary>
    AwakeInBed = 2,

    /// <summary>
    /// Out of bed in the middle of the night. Stored as <see cref="Awake"/> on iOS.
    /// </summary>
    OutOfBed = 3,

    /// <summary>
    /// Asleep, without a known stage
    /// </summary>
    Sleeping = 4,

    /// <summary>
    /// Light sleep, which Apple calls core sleep
    /// </summary>
    Light = 5,

    /// <summary>
    /// Deep sleep
    /// </summary>
    Deep = 6,

    /// <summary>
    /// REM sleep
    /// </summary>
    Rem = 7
}
