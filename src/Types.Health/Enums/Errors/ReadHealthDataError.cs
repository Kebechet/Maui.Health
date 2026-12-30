namespace Kebechet.Types.Health.Enums.Errors;

/// <summary>
/// Read failures a caller is expected to handle differently from a generic failure. Any other
/// failed read leaves <see cref="Models.Result{TError}.Error"/> null and carries the platform
/// exception on <see cref="Models.Result.ErrorException"/>.
/// </summary>
public enum ReadHealthDataError
{
    /// <summary>
    /// Health Connect serves reads only to an app in the foreground unless it holds
    /// READ_HEALTH_DATA_IN_BACKGROUND. The app was in the background without it, so Health Connect
    /// refused the read or limited it to the app's own records; <see cref="Models.Result.ErrorException"/>
    /// says which. The same read succeeds once the app is in the foreground again; to read from the
    /// background, request the permission with canRequestBackgroundReadPermission. Android only.
    /// https://developer.android.com/health-and-fitness/guides/health-connect/develop/read-data#background-reads
    /// </summary>
    BackgroundReadNotPermitted,

    /// <summary>
    /// The read permission is not granted: the user refused it, or a read made with <c>shouldCheckPermissions: false</c>
    /// reached a type nobody asked for. Android only; HealthKit returns no data for a refused read instead.
    /// </summary>
    PermissionDenied,

    /// <summary>
    /// The caller's cancellation token fired while the operation waited for its permission request.
    /// </summary>
    Cancelled,

    /// <summary>
    /// The health platform is not available: Health Connect is missing or needs an update on Android, HealthKit is not
    /// available on this device, or the platform has no health store at all (Windows, Mac Catalyst).
    /// <see cref="Models.Result.ErrorException"/> carries the details. Nothing was read; the same read cannot succeed
    /// on this device until the platform is available.
    /// </summary>
    SdkUnavailable,

    /// <summary>
    /// The health platform is there, but it has no such data type, or this version of it doesn't yet. Not the same as
    /// no data: the read can't succeed on this device. The status of its permission is
    /// <see cref="HealthPermissionStatus.Unavailable"/>, which <c>IHealthService.GetPermissionStatuses</c> tells
    /// without a read.
    /// </summary>
    DataTypeNotSupported,
}
