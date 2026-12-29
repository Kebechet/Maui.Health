using HealthKit;
using Maui.Health.Platforms.iOS;

namespace Maui.Health.Services;

public partial class MirroredWorkoutService
{
    // HealthKit calls the handler only while its store lives.
    private HKHealthStore? _healthStore;

    public partial bool IsSupported => OperatingSystem.IsIOSVersionAtLeast(17) && HKHealthStore.IsHealthDataAvailable;

    public partial void Listen()
    {
        if (!IsSupported || !OperatingSystem.IsIOSVersionAtLeast(17) || _healthStore is not null)
        {
            return;
        }

        _healthStore = new HKHealthStore();
        _healthStore.WorkoutSessionMirroringStartHandler = OnSessionStarted;
    }

    private void OnSessionStarted(HKWorkoutSession session)
    {
        if (OperatingSystem.IsIOSVersionAtLeast(17))
        {
            Start(MirroredWorkoutSession.Open(session, _logger));
        }
    }
}
