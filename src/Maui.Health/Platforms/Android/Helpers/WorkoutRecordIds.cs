namespace Maui.Health.Platforms.Android.Helpers;

/// <summary>
/// The ids that the app gives the records of a workout (Health Connect's client record ids). Health Connect stores a
/// record with a known client record id over the one before, so a workout that is written twice is there once.
/// https://developer.android.com/health-and-fitness/health-connect/sync-data
/// </summary>
internal static class WorkoutRecordIds
{
    internal static string GetEnergyRecordId(string workoutRecordId)
    {
        return $"{workoutRecordId}:energy";
    }

    internal static string GetDistanceRecordId(string workoutRecordId)
    {
        return $"{workoutRecordId}:distance";
    }
}
