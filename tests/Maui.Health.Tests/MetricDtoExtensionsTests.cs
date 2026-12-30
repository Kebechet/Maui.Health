using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Extensions;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;
using Xunit;

namespace Maui.Health.Tests;

public class MetricDtoExtensionsTests
{
    [Fact]
    public void TotalCalories_MultipleRecords_SumsEnergy()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var calories = new List<ActiveCaloriesBurnedDto>
        {
            new() { Id = "1", DataSdk = HealthDataSdk.GoogleHealthConnect, DataOrigin = "com.test", Timestamp = now, Energy = 100.5, Unit = "kcal", StartTime = now, EndTime = now.AddMinutes(30) },
            new() { Id = "2", DataSdk = HealthDataSdk.GoogleHealthConnect, DataOrigin = "com.test", Timestamp = now, Energy = 200.3, Unit = "kcal", StartTime = now, EndTime = now.AddMinutes(30) },
            new() { Id = "3", DataSdk = HealthDataSdk.GoogleHealthConnect, DataOrigin = "com.test", Timestamp = now, Energy = 50.2, Unit = "kcal", StartTime = now, EndTime = now.AddMinutes(30) },
        };

        // Act
        var total = calories.TotalCalories();

        // Assert
        Assert.Equal(351.0, total, precision: 1);
    }

    [Fact]
    public void TotalCalories_EmptyList_ReturnsZero()
    {
        // Arrange
        var calories = new List<ActiveCaloriesBurnedDto>();

        // Act
        var total = calories.TotalCalories();

        // Assert
        Assert.Equal(0, total);
    }

    [Fact]
    public void TotalCalories_SingleRecord_ReturnsSameValue()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var calories = new List<ActiveCaloriesBurnedDto>
        {
            new() { Id = "1", DataSdk = HealthDataSdk.GoogleHealthConnect, DataOrigin = "com.test", Timestamp = now, Energy = 42.7, Unit = "kcal", StartTime = now, EndTime = now.AddMinutes(30) },
        };

        // Act
        var total = calories.TotalCalories();

        // Assert
        Assert.Equal(42.7, total);
    }

    [Fact]
    public void GetRequiredPermission_EachReadableType_AsksToReadIt()
    {
        // Act
        HealthPermissionDto[] permissions =
        [
            MetricDtoExtensions.GetRequiredPermission<StepsDto>(),
            MetricDtoExtensions.GetRequiredPermission<RestingHeartRateDto>(),
            MetricDtoExtensions.GetRequiredPermission<OxygenSaturationDto>(),
            MetricDtoExtensions.GetRequiredPermission<HydrationDto>(),
            MetricDtoExtensions.GetRequiredPermission<MindfulnessSessionDto>(),
            MetricDtoExtensions.GetRequiredPermission<SleepSessionDto>(),
            MetricDtoExtensions.GetRequiredPermission<HeartRateVariabilityRmssdDto>(),
            MetricDtoExtensions.GetRequiredPermission<HeartRateVariabilitySdnnDto>(),
            MetricDtoExtensions.GetRequiredPermission<StateOfMindDto>(),
            MetricDtoExtensions.GetRequiredPermission<WorkoutEffortDto>(),
            MetricDtoExtensions.GetRequiredPermission<ActivityRingsDto>(),
        ];

        // Assert
        Assert.Equal(
            [HealthDataType.Steps, HealthDataType.RestingHeartRate, HealthDataType.OxygenSaturation, HealthDataType.Hydration, HealthDataType.MindfulnessSession, HealthDataType.SleepSession, HealthDataType.HeartRateVariabilityRmssd, HealthDataType.HeartRateVariabilitySdnn, HealthDataType.StateOfMind, HealthDataType.WorkoutEffort, HealthDataType.ActivityRings],
            permissions.Select(x => x.HealthDataType));
        Assert.All(permissions, x => Assert.Equal(PermissionType.Read, x.PermissionType));
    }

    [Fact]
    public void GetRequiredWritePermission_EachWritableType_AsksToWriteIt()
    {
        // Act
        HealthPermissionDto[] permissions =
        [
            MetricDtoExtensions.GetRequiredWritePermission<StepsWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<RestingHeartRateWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<OxygenSaturationWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<HydrationWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<MindfulnessSessionWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<SleepSessionWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<HeartRateVariabilityRmssdWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<HeartRateVariabilitySdnnWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<StateOfMindWriteData>(),
            MetricDtoExtensions.GetRequiredWritePermission<WorkoutEffortWriteData>(),
        ];

        // Assert
        Assert.Equal(
            [HealthDataType.Steps, HealthDataType.RestingHeartRate, HealthDataType.OxygenSaturation, HealthDataType.Hydration, HealthDataType.MindfulnessSession, HealthDataType.SleepSession, HealthDataType.HeartRateVariabilityRmssd, HealthDataType.HeartRateVariabilitySdnn, HealthDataType.StateOfMind, HealthDataType.WorkoutEffort],
            permissions.Select(x => x.HealthDataType));
        Assert.All(permissions, x => Assert.Equal(PermissionType.Write, x.PermissionType));
    }
}
