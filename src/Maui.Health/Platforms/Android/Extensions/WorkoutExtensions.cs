using AndroidX.Health.Connect.Client.Records;
using AndroidX.Health.Connect.Client.Records.Metadata;
using Java.Time;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;
using Maui.Health.Platforms.Android.Enums;
using Maui.Health.Platforms.Android.Helpers;
using Maui.Health.Platforms.Android.Reflection.Units;
using Device = AndroidX.Health.Connect.Client.Records.Metadata.Device;
using HealthDeviceType = Android.Health.Connect.DataTypes.HealthDeviceType;

namespace Maui.Health.Platforms.Android.Extensions;

internal static class WorkoutExtensions
{
    /// <summary>
    /// Converts a Java.Lang.Object to a WorkoutDto (simple conversion without heart rate data)
    /// </summary>
    public static WorkoutDto? ToWorkoutDto(this Java.Lang.Object record)
    {
        if (record is not ExerciseSessionRecord exerciseRecord)
        {
            return null;
        }

        var startTime = exerciseRecord.StartTime.ToDateTimeOffset();
        var endTime = exerciseRecord.EndTime.ToDateTimeOffset();
        var activityType = ((ExerciseType)exerciseRecord.ExerciseType).ToActivityType();
        string? title = exerciseRecord.Title;

        return new WorkoutDto
        {
            Id = exerciseRecord.Metadata.Id,
            DataOrigin = exerciseRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = HealthRecordExtensions.CreateDeviceDetail(exerciseRecord.Metadata.Device),
            Timestamp = startTime,
            ActivityType = activityType,
            Title = title,
            StartTime = startTime,
            EndTime = endTime
        };
    }

    /// <summary>
    /// Converts a WorkoutDto to the records that Health Connect keeps of a workout: the exercise session first, then its
    /// energy and its distance, when it has them and the app may write them.
    /// Note: EndTime must not be null (only for completed workouts)
    /// </summary>
    /// <param name="dto">The workout</param>
    /// <param name="version">Has to be higher than at the last write of the same workout, so that this one replaces it</param>
    /// <param name="canWriteEnergy">Whether the app has the permission for active calories</param>
    /// <param name="canWriteDistance">Whether the app has the permission for distances</param>
    public static List<Java.Lang.Object>? ToWorkoutRecords(this WorkoutDto dto, long version, bool canWriteEnergy, bool canWriteDistance)
    {
        // Can only write completed workouts (with EndTime) to Health Connect
        if (dto.EndTime is null)
        {
            return null;
        }

        var offset = ZoneOffsetExtensions.GetCurrent();
        var startTime = dto.StartTime.ToJavaInstant()!;
        var endTime = dto.EndTime.Value.ToJavaInstant()!;
        var device = dto.Device.ToMetadataDevice();
        var recordId = string.IsNullOrEmpty(dto.Id) ? Guid.NewGuid().ToString() : dto.Id;

        var records = new List<Java.Lang.Object>
        {
            new ExerciseSessionRecord(
                startTime,
                offset,
                endTime,
                offset,
                CreateMetadata(recordId, version, device),
                (int)dto.ActivityType.ToExerciseType(),
                !string.IsNullOrEmpty(dto.Title) ? dto.Title : null,
                null
            )
        };

        if (dto.EnergyBurned > 0 && canWriteEnergy)
        {
            records.Add(new ActiveCaloriesBurnedRecord(
                startTime,
                offset,
                endTime,
                offset,
                EnergyReflection.FromKilocalories(dto.EnergyBurned.Value),
                CreateMetadata(WorkoutRecordIds.GetEnergyRecordId(recordId), version, device)
            ));
        }

        if (dto.Distance > 0 && canWriteDistance)
        {
            records.Add(new DistanceRecord(
                startTime,
                offset,
                endTime,
                offset,
                LengthReflection.FromMeters(dto.Distance.Value),
                CreateMetadata(WorkoutRecordIds.GetDistanceRecordId(recordId), version, device)
            ));
        }

        return records;
    }

    private static Metadata CreateMetadata(string recordId, long version, Device? device)
    {
        return device is null
            ? Metadata.ManualEntry(recordId, version)
            : Metadata.ActivelyRecorded(device, recordId, version);
    }

    private static Device? ToMetadataDevice(this DeviceDetail? deviceDetail)
    {
        if (deviceDetail is null)
        {
            return null;
        }

        var isKnownType = Enum.TryParse<HealthDeviceType>(deviceDetail.DeviceType, ignoreCase: true, out var deviceType);
        return new Device(isKnownType ? (int)deviceType : Device.TypeUnknown, deviceDetail.Manufacturer, deviceDetail.Model);
    }
}
