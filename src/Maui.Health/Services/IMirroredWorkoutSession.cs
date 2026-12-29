namespace Maui.Health.Services;

/// <summary>
/// What <see cref="MirroredWorkout"/> needs of the platform's session.
/// </summary>
internal interface IMirroredWorkoutSession
{
    void Pause();

    void Resume();

    void End();
}
