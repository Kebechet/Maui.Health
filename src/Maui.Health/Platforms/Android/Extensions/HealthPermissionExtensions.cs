using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models;

namespace Maui.Health.Platforms.Android.Extensions;

internal static class HealthPermissionExtensions
{
    private static readonly string _permissionsPrefix = "android.permission.health.";
    private const string _exercisePermissionName = "EXERCISE";
    private const string _heartRateVariabilityPermissionName = "HEART_RATE_VARIABILITY";
    private const string _mindfulnessPermissionName = "MINDFULNESS";
    private const string _sleepPermissionName = "SLEEP";

    internal static List<string> ToStrings(this HealthPermissionDto healthPermission)
    {
        var partialPermissionNames = new List<string>();

        // Health Connect names the permission of a session without the word, and the one of RMSSD without the statistic
        var permissionNameWithoutPrefix = healthPermission.HealthDataType switch
        {
            HealthDataType.ExerciseSession => _exercisePermissionName,
            HealthDataType.HeartRateVariabilityRmssd => _heartRateVariabilityPermissionName,
            HealthDataType.MindfulnessSession => _mindfulnessPermissionName,
            HealthDataType.SleepSession => _sleepPermissionName,
            _ => healthPermission.HealthDataType.ToString().ToScreamingSnakeCase()
        };

        if (healthPermission.PermissionType.HasFlag(PermissionType.Read))
        {
            partialPermissionNames.Add($"READ_{permissionNameWithoutPrefix}");
        }

        if (healthPermission.PermissionType.HasFlag(PermissionType.Write))
        {
            partialPermissionNames.Add($"WRITE_{permissionNameWithoutPrefix}");
        }

        return partialPermissionNames
            .Select(partialPermissionName => $"{_permissionsPrefix}{partialPermissionName}")
            .ToList();
    }
}
