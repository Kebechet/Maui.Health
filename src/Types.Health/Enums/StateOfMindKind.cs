namespace Kebechet.Types.Health.Enums;

/// <summary>
/// What a state of mind is about. The numbers are the ones of HealthKit.
/// iOS: https://developer.apple.com/documentation/healthkit/hkstateofmind/kind-swift.enum
/// </summary>
public enum StateOfMindKind
{
    /// <summary>
    /// How the user feels right now
    /// </summary>
    MomentaryEmotion = 1,

    /// <summary>
    /// How the user felt on the whole day
    /// </summary>
    DailyMood = 2
}
