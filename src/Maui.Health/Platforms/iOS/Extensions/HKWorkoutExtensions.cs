using Foundation;
using HealthKit;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;

namespace Maui.Health.Platforms.iOS.Extensions;

internal static class HKWorkoutExtensions
{
    /// <summary>
    /// Converts a WorkoutDto to an HKObject (HKWorkout) for writing to HealthKit
    /// </summary>
    public static HKObject? ToHKObject(this WorkoutDto workoutDto)
    {
        return workoutDto.ToHKWorkout();
    }

    /// <summary>
    /// Converts a WorkoutDto to an HKWorkout for writing to HealthKit
    /// Note: EndTime must not be null (only for completed workouts)
    /// </summary>
    public static HKWorkout? ToHKWorkout(this WorkoutDto dto)
    {
        // Can only write completed workouts (with EndTime) to HealthKit
        if (dto.EndTime is null)
        {
            return null;
        }

        var activityType = dto.ActivityType.ToHKWorkoutActivityType();
        var startDate = dto.StartTime.ToNSDate();
        var endDate = dto.EndTime.Value.ToNSDate();
        var duration = (dto.EndTime.Value - dto.StartTime).TotalSeconds;

        HKQuantity? totalEnergyBurned = null;
        if (dto.EnergyBurned is not null)
        {
            totalEnergyBurned = HKQuantity.FromQuantity(HKUnit.Kilocalorie, dto.EnergyBurned.Value);
        }

        HKQuantity? totalDistance = null;
        if (dto.Distance is not null)
        {
            totalDistance = HKQuantity.FromQuantity(HKUnit.Meter, dto.Distance.Value);
        }

        return HKWorkout.Create(
            activityType,
            startDate,
            endDate,
            duration,
            totalEnergyBurned,
            totalDistance,
            dto.Device.ToHKDevice(),
            CreateSyncMetadata(dto.Id)
        );
    }

    /// <summary>
    /// Metadata that names the workout by its own id, so that writing it again replaces it: HealthKit swaps an object
    /// for one with the same sync identifier and a greater version, which the current time gives.
    /// Mirrors the quantity-sample write path so future update flows can rely on every
    /// SDK-authored workout carrying an <c>HKMetadataKeySyncIdentifier</c>.
    /// https://developer.apple.com/documentation/healthkit/hkmetadatakeysyncidentifier
    /// </summary>
    private static NSMutableDictionary<NSString, NSObject> CreateSyncMetadata(string workoutId)
        => new()
        {
            [HKMetadataKey.SyncIdentifier] = new NSString(string.IsNullOrEmpty(workoutId) ? Guid.NewGuid().ToString() : workoutId),
            [HKMetadataKey.SyncVersion] = NSNumber.FromInt64(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
        };

    private static HKDevice? ToHKDevice(this DeviceDetail? deviceDetail)
    {
        if (deviceDetail is null)
        {
            return null;
        }

        return new HKDevice(
            deviceDetail.Name,
            deviceDetail.Manufacturer,
            deviceDetail.Model,
            deviceDetail.HardwareVersion,
            firmwareVersion: null,
            deviceDetail.SoftwareVersion,
            localIdentifier: null,
            deviceDetail.Id);
    }
}
