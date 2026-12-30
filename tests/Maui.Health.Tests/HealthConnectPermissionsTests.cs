using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Enums.Errors;
using Kebechet.Types.Health.Models;
using Maui.Health.Platforms.Android;
using Maui.Health.Platforms.Android.Helpers;
using Maui.Health.Services;
using Xunit;

namespace Maui.Health.Tests;

public class HealthConnectPermissionsTests
{
    private const string ReadSteps = "android.permission.health.READ_STEPS";
    private const string ReadWeight = "android.permission.health.READ_WEIGHT";
    private const string WriteWeight = "android.permission.health.WRITE_WEIGHT";

    private static readonly HealthPermissionDto _readSteps = new()
    {
        HealthDataType = HealthDataType.Steps,
        PermissionType = PermissionType.Read,
    };

    private static readonly HealthPermissionDto _readWriteWeight = new()
    {
        HealthDataType = HealthDataType.Weight,
        PermissionType = PermissionType.Read | PermissionType.Write,
    };

    private static readonly Func<HealthDataType, bool> _isEveryTypeSupported = _ => true;

    [Fact]
    public void ToRequestResult_DataTypesGrantedAndExtrasRefused_IsSuccessWithTheExtrasReportedApart()
    {
        // Arrange
        var grantedPermissions = new HashSet<string> { ReadSteps };

        // Act
        var result = HealthConnectPermissions.ToRequestResult(
            [_readSteps],
            grantedPermissions,
            _isEveryTypeSupported,
            isFullHistoryReadRequested: true,
            isBackgroundReadRequested: true,
            isPermissionScreenShown: true);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Empty(result.DeniedPermissions);
        Assert.Equal(HealthPermissionStatus.Denied, result.FullHistoryReadStatus);
        Assert.Equal(HealthPermissionStatus.Denied, result.BackgroundReadStatus);
        Assert.True(result.IsPermissionScreenShown);
    }

    [Fact]
    public void ToRequestResult_ExtrasGranted_ReportsThemGranted()
    {
        // Arrange
        var grantedPermissions = new HashSet<string>
        {
            ReadSteps,
            AndroidConstant.FullHistoryReadPermission,
            AndroidConstant.BackgroundReadPermission,
        };

        // Act
        var result = HealthConnectPermissions.ToRequestResult(
            [_readSteps],
            grantedPermissions,
            _isEveryTypeSupported,
            isFullHistoryReadRequested: true,
            isBackgroundReadRequested: true,
            isPermissionScreenShown: false);

        // Assert
        Assert.Equal(HealthPermissionStatus.Granted, result.FullHistoryReadStatus);
        Assert.Equal(HealthPermissionStatus.Granted, result.BackgroundReadStatus);
        Assert.False(result.IsPermissionScreenShown);
    }

    [Fact]
    public void ToRequestResult_ExtrasNotRequested_LeavesTheirStatusesNull()
    {
        // Arrange
        var grantedPermissions = new HashSet<string> { ReadSteps };

        // Act
        var result = HealthConnectPermissions.ToRequestResult(
            [_readSteps],
            grantedPermissions,
            _isEveryTypeSupported,
            isFullHistoryReadRequested: false,
            isBackgroundReadRequested: false,
            isPermissionScreenShown: false);

        // Assert
        Assert.Null(result.FullHistoryReadStatus);
        Assert.Null(result.BackgroundReadStatus);
    }

    [Fact]
    public void ToRequestResult_OneDataTypeRefused_ReportsExactlyThatPermissionAsDenied()
    {
        // Arrange
        var grantedPermissions = new HashSet<string> { ReadSteps, ReadWeight };

        // Act
        var result = HealthConnectPermissions.ToRequestResult(
            [_readSteps, _readWriteWeight],
            grantedPermissions,
            _isEveryTypeSupported,
            isFullHistoryReadRequested: false,
            isBackgroundReadRequested: false,
            isPermissionScreenShown: true);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(RequestPermissionError.MissingPermissions, result.Error);
        var deniedPermission = Assert.Single(result.DeniedPermissions);
        Assert.Equal(HealthDataType.Weight, deniedPermission.HealthDataType);
        Assert.Equal(PermissionType.Write, deniedPermission.PermissionType);
    }

    /// <summary>
    /// A request holding an extra the user refused twice showed no screen at all, not even for a data type, so the
    /// extras are asked for apart.
    /// </summary>
    [Fact]
    public void SplitByScreen_DataTypesAndExtras_SeparatesTheExtras()
    {
        // Arrange
        List<string> missingPermissions =
        [
            ReadSteps,
            AndroidConstant.FullHistoryReadPermission,
            WriteWeight,
            AndroidConstant.BackgroundReadPermission,
        ];

        // Act
        var (dataTypePermissions, extraPermissions) = HealthConnectPermissions.SplitByScreen(missingPermissions);

        // Assert
        Assert.Equal([ReadSteps, WriteWeight], dataTypePermissions);
        Assert.Equal([AndroidConstant.FullHistoryReadPermission, AndroidConstant.BackgroundReadPermission], extraPermissions);
    }

    [Fact]
    public void HasAnyDataTypeReadPermission_OnlyExtrasGranted_ReturnsFalse()
    {
        // Arrange
        var grantedPermissions = new HashSet<string> { AndroidConstant.FullHistoryReadPermission, AndroidConstant.BackgroundReadPermission };

        // Act
        var hasAnyDataTypeReadPermission = HealthConnectPermissions.HasAnyDataTypeReadPermission(grantedPermissions);

        // Assert
        Assert.False(hasAnyDataTypeReadPermission);
    }

    /// <summary>
    /// Full history and background access widen what the app can read; with write access alone they grant nothing.
    /// </summary>
    [Fact]
    public void HasAnyDataTypeReadPermission_OnlyAWriteGranted_ReturnsFalse()
    {
        // Arrange
        var grantedPermissions = new HashSet<string> { WriteWeight };

        // Act
        var hasAnyDataTypeReadPermission = HealthConnectPermissions.HasAnyDataTypeReadPermission(grantedPermissions);

        // Assert
        Assert.False(hasAnyDataTypeReadPermission);
    }

    [Fact]
    public void HasAnyDataTypeReadPermission_DataTypeReadGranted_ReturnsTrue()
    {
        // Arrange
        var grantedPermissions = new HashSet<string> { AndroidConstant.BackgroundReadPermission, ReadSteps };

        // Act
        var hasAnyDataTypeReadPermission = HealthConnectPermissions.HasAnyDataTypeReadPermission(grantedPermissions);

        // Assert
        Assert.True(hasAnyDataTypeReadPermission);
    }

    [Fact]
    public void ToStatuses_Distance_UsesHealthConnectsNameForIt()
    {
        // Arrange
        var writeDistance = new HealthPermissionDto
        {
            HealthDataType = HealthDataType.Distance,
            PermissionType = PermissionType.Write,
        };
        var grantedPermissions = new HashSet<string> { "android.permission.health.WRITE_DISTANCE" };

        // Act
        var statuses = HealthConnectPermissions.ToStatuses([writeDistance], grantedPermissions, _isEveryTypeSupported);

        // Assert
        var status = Assert.Single(statuses);
        Assert.Equal(HealthPermissionStatus.Granted, status.Status);
    }

    [Theory]
    [InlineData(HealthDataType.ActiveCaloriesBurned, "android.permission.health.READ_ACTIVE_CALORIES_BURNED")]
    [InlineData(HealthDataType.BasalBodyTemperature, "android.permission.health.READ_BASAL_BODY_TEMPERATURE")]
    [InlineData(HealthDataType.BasalMetabolicRate, "android.permission.health.READ_BASAL_METABOLIC_RATE")]
    [InlineData(HealthDataType.BloodGlucose, "android.permission.health.READ_BLOOD_GLUCOSE")]
    [InlineData(HealthDataType.BloodPressure, "android.permission.health.READ_BLOOD_PRESSURE")]
    [InlineData(HealthDataType.BodyFat, "android.permission.health.READ_BODY_FAT")]
    [InlineData(HealthDataType.BodyTemperature, "android.permission.health.READ_BODY_TEMPERATURE")]
    [InlineData(HealthDataType.Distance, "android.permission.health.READ_DISTANCE")]
    [InlineData(HealthDataType.ExerciseSession, "android.permission.health.READ_EXERCISE")]
    [InlineData(HealthDataType.HeartRate, "android.permission.health.READ_HEART_RATE")]
    [InlineData(HealthDataType.HeartRateVariabilityRmssd, "android.permission.health.READ_HEART_RATE_VARIABILITY")]
    [InlineData(HealthDataType.Height, "android.permission.health.READ_HEIGHT")]
    [InlineData(HealthDataType.Hydration, "android.permission.health.READ_HYDRATION")]
    [InlineData(HealthDataType.LeanBodyMass, "android.permission.health.READ_LEAN_BODY_MASS")]
    [InlineData(HealthDataType.MindfulnessSession, "android.permission.health.READ_MINDFULNESS")]
    [InlineData(HealthDataType.OxygenSaturation, "android.permission.health.READ_OXYGEN_SATURATION")]
    [InlineData(HealthDataType.RespiratoryRate, "android.permission.health.READ_RESPIRATORY_RATE")]
    [InlineData(HealthDataType.RestingHeartRate, "android.permission.health.READ_RESTING_HEART_RATE")]
    [InlineData(HealthDataType.SleepSession, "android.permission.health.READ_SLEEP")]
    [InlineData(HealthDataType.Steps, "android.permission.health.READ_STEPS")]
    [InlineData(HealthDataType.Vo2Max, "android.permission.health.READ_VO2_MAX")]
    [InlineData(HealthDataType.Weight, "android.permission.health.READ_WEIGHT")]
    public void ToStatuses_DataType_HasTheNameOfHealthConnectsPermission(HealthDataType healthDataType, string grantedPermission)
    {
        // Arrange
        var readPermission = new HealthPermissionDto { HealthDataType = healthDataType, PermissionType = PermissionType.Read };
        var grantedPermissions = new HashSet<string> { grantedPermission };

        // Act
        var statuses = HealthConnectPermissions.ToStatuses([readPermission], grantedPermissions, _isEveryTypeSupported);

        // Assert
        var status = Assert.Single(statuses);
        Assert.Equal(HealthPermissionStatus.Granted, status.Status);
    }

    /// <summary>
    /// Denied would say that the user refused it, and an app would send them to the settings, where it isn't.
    /// </summary>
    [Fact]
    public void ToRequestResult_TypeHealthConnectDoesNotHave_ReportsItUnavailableAndTheOthersAsTheyAre()
    {
        // Arrange
        var readMindfulness = new HealthPermissionDto
        {
            HealthDataType = HealthDataType.MindfulnessSession,
            PermissionType = PermissionType.Read,
        };
        var grantedPermissions = new HashSet<string> { ReadSteps };

        // Act
        var result = HealthConnectPermissions.ToRequestResult(
            [_readSteps, readMindfulness],
            grantedPermissions,
            healthDataType => healthDataType != HealthDataType.MindfulnessSession,
            isFullHistoryReadRequested: false,
            isBackgroundReadRequested: false,
            isPermissionScreenShown: false);

        // Assert
        Assert.Equal(RequestPermissionError.MissingPermissions, result.Error);
        Assert.Equal(
            [HealthPermissionStatus.Granted, HealthPermissionStatus.Unavailable],
            result.PermissionStatuses.Select(x => x.Status));
        var deniedPermission = Assert.Single(result.DeniedPermissions);
        Assert.Equal(HealthDataType.MindfulnessSession, deniedPermission.HealthDataType);
    }

    [Fact]
    public void ToStatuses_WriteOnlyPermission_ReportsOnlyTheWrite()
    {
        // Arrange
        var writeWeight = new HealthPermissionDto
        {
            HealthDataType = HealthDataType.Weight,
            PermissionType = PermissionType.Write,
        };
        var grantedPermissions = new HashSet<string> { WriteWeight };

        // Act
        var statuses = HealthConnectPermissions.ToStatuses([writeWeight], grantedPermissions, _isEveryTypeSupported);

        // Assert
        var status = Assert.Single(statuses);
        Assert.Equal(PermissionType.Write, status.Permission.PermissionType);
        Assert.Equal(HealthPermissionStatus.Granted, status.Status);
    }

    [Fact]
    public void ToStatuses_ReadWritePermission_ReportsReadAndWriteSeparately()
    {
        // Arrange
        var grantedPermissions = new HashSet<string> { ReadWeight };

        // Act
        var statuses = HealthConnectPermissions.ToStatuses([_readSteps, _readWriteWeight], grantedPermissions, _isEveryTypeSupported);

        // Assert
        Assert.Equal(3, statuses.Count);
        Assert.Contains(statuses, x => x.Permission.HealthDataType == HealthDataType.Steps &&
            x.Permission.PermissionType == PermissionType.Read &&
            x.Status == HealthPermissionStatus.Denied);
        Assert.Contains(statuses, x => x.Permission.HealthDataType == HealthDataType.Weight &&
            x.Permission.PermissionType == PermissionType.Read &&
            x.Status == HealthPermissionStatus.Granted);
        Assert.Contains(statuses, x => x.Permission.HealthDataType == HealthDataType.Weight &&
            x.Permission.PermissionType == PermissionType.Write &&
            x.Status == HealthPermissionStatus.Denied);
    }

    [Fact]
    public void ToRequestResult_Always_ReportsAStatusForEveryRequestedPermission()
    {
        // Arrange
        var grantedPermissions = new HashSet<string> { ReadSteps, ReadWeight, WriteWeight };

        // Act
        var result = HealthConnectPermissions.ToRequestResult(
            [_readSteps, _readWriteWeight],
            grantedPermissions,
            _isEveryTypeSupported,
            isFullHistoryReadRequested: false,
            isBackgroundReadRequested: false,
            isPermissionScreenShown: false);

        // Assert
        Assert.Equal(3, result.PermissionStatuses.Count);
        Assert.All(result.PermissionStatuses, x => Assert.Equal(HealthPermissionStatus.Granted, x.Status));
    }

    [Fact]
    public void ToUnavailable_Always_ReportsEveryReadAndWriteUnavailable()
    {
        // Arrange & Act
        var statuses = PermissionStatuses.ToUnavailable([_readSteps, _readWriteWeight]);

        // Assert
        Assert.Equal(3, statuses.Count);
        Assert.All(statuses, x => Assert.Equal(HealthPermissionStatus.Unavailable, x.Status));
    }
}
