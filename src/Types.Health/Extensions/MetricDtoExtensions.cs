using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;

namespace Kebechet.Types.Health.Extensions;

/// <summary>
/// Extension methods for health metric DTOs (permission mapping, aggregation).
/// </summary>
public static class MetricDtoExtensions
{
    /// <summary>
    /// Calculates the total calories from a collection of ActiveCaloriesBurnedDto records
    /// </summary>
    public static double TotalCalories(this IEnumerable<ActiveCaloriesBurnedDto> calories)
    {
        return calories.Sum(c => c.Energy);
    }

    /// <summary>
    /// Maps a read DTO type to its corresponding HealthDataType enum value
    /// </summary>
    public static HealthDataType GetHealthDataType<TDto>() where TDto : HealthMetricBase
    {
        return typeof(TDto).Name switch
        {
            nameof(StepsDto) => HealthDataType.Steps,
            nameof(WeightDto) => HealthDataType.Weight,
            nameof(HeightDto) => HealthDataType.Height,
            nameof(ActiveCaloriesBurnedDto) => HealthDataType.ActiveCaloriesBurned,
            nameof(HeartRateDto) => HealthDataType.HeartRate,
            nameof(WorkoutDto) => HealthDataType.ExerciseSession,
            nameof(BodyFatDto) => HealthDataType.BodyFat,
            nameof(Vo2MaxDto) => HealthDataType.Vo2Max,
            nameof(RestingHeartRateDto) => HealthDataType.RestingHeartRate,
            nameof(HeartRateVariabilityRmssdDto) => HealthDataType.HeartRateVariabilityRmssd,
            nameof(HeartRateVariabilitySdnnDto) => HealthDataType.HeartRateVariabilitySdnn,
            nameof(OxygenSaturationDto) => HealthDataType.OxygenSaturation,
            nameof(HydrationDto) => HealthDataType.Hydration,
            nameof(MindfulnessSessionDto) => HealthDataType.MindfulnessSession,
            nameof(SleepSessionDto) => HealthDataType.SleepSession,
            nameof(StateOfMindDto) => HealthDataType.StateOfMind,
            nameof(ActivityRingsDto) => HealthDataType.ActivityRings,
            nameof(WorkoutEffortDto) => HealthDataType.WorkoutEffort,
            //nameof(BloodPressureDto) => HealthDataType.BloodPressure,
            _ => throw new NotSupportedException($"DTO type {typeof(TDto).Name} is not supported")
        };
    }

    /// <summary>
    /// Maps a write DTO type to its corresponding HealthDataType enum value
    /// </summary>
    public static HealthDataType GetWriteHealthDataType<TDto>() where TDto : IHealthWritable
    {
        return typeof(TDto).Name switch
        {
            nameof(StepsWriteData) => HealthDataType.Steps,
            nameof(WeightWriteData) => HealthDataType.Weight,
            nameof(HeightWriteData) => HealthDataType.Height,
            nameof(ActiveCaloriesBurnedWriteData) => HealthDataType.ActiveCaloriesBurned,
            nameof(HeartRateWriteData) => HealthDataType.HeartRate,
            nameof(BodyFatWriteData) => HealthDataType.BodyFat,
            nameof(Vo2MaxWriteData) => HealthDataType.Vo2Max,
            nameof(RestingHeartRateWriteData) => HealthDataType.RestingHeartRate,
            nameof(HeartRateVariabilityRmssdWriteData) => HealthDataType.HeartRateVariabilityRmssd,
            nameof(HeartRateVariabilitySdnnWriteData) => HealthDataType.HeartRateVariabilitySdnn,
            nameof(OxygenSaturationWriteData) => HealthDataType.OxygenSaturation,
            nameof(HydrationWriteData) => HealthDataType.Hydration,
            nameof(MindfulnessSessionWriteData) => HealthDataType.MindfulnessSession,
            nameof(SleepSessionWriteData) => HealthDataType.SleepSession,
            nameof(StateOfMindWriteData) => HealthDataType.StateOfMind,
            nameof(WorkoutEffortWriteData) => HealthDataType.WorkoutEffort,
            //nameof(BloodPressureWriteData) => HealthDataType.BloodPressure,
            _ => throw new NotSupportedException($"Write DTO type {typeof(TDto).Name} is not supported")
        };
    }

    /// <summary>
    /// Gets the read permission required for a specific read DTO type
    /// </summary>
    public static HealthPermissionDto GetRequiredPermission<TDto>() where TDto : HealthMetricBase
    {
        return new HealthPermissionDto
        {
            HealthDataType = GetHealthDataType<TDto>(),
            PermissionType = PermissionType.Read
        };
    }

    /// <summary>
    /// Gets the write permission required for a specific write DTO type
    /// </summary>
    public static HealthPermissionDto GetRequiredWritePermission<TDto>() where TDto : IHealthWritable
    {
        return new HealthPermissionDto
        {
            HealthDataType = GetWriteHealthDataType<TDto>(),
            PermissionType = PermissionType.Write
        };
    }
}