namespace Kebechet.Types.Health.Enums;

/// <summary>
/// What the user did in a mindfulness session. Only Health Connect stores it.
/// https://developer.android.com/reference/androidx/health/connect/client/records/MindfulnessSessionRecord
/// </summary>
public enum MindfulnessSessionType
{
    /// <summary>
    /// Meditation
    /// </summary>
    Meditation = 1,

    /// <summary>
    /// Guided breathing
    /// </summary>
    Breathing = 2,

    /// <summary>
    /// Listening to music or soundscapes
    /// </summary>
    Music = 3,

    /// <summary>
    /// Stretching or other movement
    /// </summary>
    Movement = 4,

    /// <summary>
    /// A session without guidance
    /// </summary>
    Unguided = 5,
}
