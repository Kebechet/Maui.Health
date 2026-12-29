namespace Maui.Health.Services;

/// <summary>
/// Shows a workout that runs on the Apple Watch on the iPhone, while it runs. The watch app starts it with
/// <c>startMirroringToCompanionDevice</c>.
/// https://developer.apple.com/documentation/healthkit/building-a-multidevice-workout-app
/// </summary>
public interface IMirroredWorkoutService
{
    /// <summary>
    /// Whether this device can show a workout of a watch: an iPhone with iOS 17 or later. False on Android, whose
    /// watches have no such session.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// The workout that the watch shares now, or null. A page that opens later than the workout finds it here.
    /// </summary>
    MirroredWorkout? Current { get; }

    /// <summary>
    /// The watch started to share a workout, or shares it again after it was out of reach. HealthKit raises it on a
    /// background thread.
    /// </summary>
    event EventHandler<MirroredWorkout>? Started;

    /// <summary>
    /// Waits for workouts from now on. Call it while the app starts: iOS starts the app in the background for a workout
    /// and gives it only to an app that already waits. Does nothing when it is not <see cref="IsSupported"/>.
    /// https://developer.apple.com/documentation/healthkit/hkhealthstore/workoutsessionmirroringstarthandler
    /// </summary>
    void Listen();
}
