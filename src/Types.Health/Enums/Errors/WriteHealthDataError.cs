namespace Kebechet.Types.Health.Enums.Errors;

/// <summary>
/// Errors that can occur when writing health data via
/// <c>IHealthService.WriteHealthData</c> or a workout via <c>IHealthWorkoutService.Write</c>.
/// </summary>
public enum WriteHealthDataError
{
    /// <summary>
    /// The current platform does not support writing health data at all.
    /// Returned by the Windows and macOS Catalyst stubs, and by the iOS path when
    /// <c>HKHealthStore.IsHealthDataAvailable</c> is false.
    /// </summary>
    NotSupported = 1,

    /// <summary>
    /// Android only: Health Connect SDK is unavailable or needs an update.
    /// Check <see cref="Kebechet.Types.Health.Models.Result.ErrorException"/> for the underlying SDK status.
    /// </summary>
    SdkUnavailable = 2,

    /// <summary>
    /// The user did not grant the permission required to write this data type, or the
    /// up-front permission request failed.
    /// </summary>
    PermissionDenied = 3,

    /// <summary>
    /// One of the input DTOs could not be converted to the native record type
    /// (Android Health Connect record / iOS <c>HKObject</c>). The offending input
    /// is implementation-specific; the whole batch is rejected.
    /// </summary>
    DtoConversionFailed = 4,

    /// <summary>
    /// The native store rejected the write (Android <c>insertRecords</c> returned no
    /// response, or iOS <c>HKHealthStore.SaveAll</c> returned false). No records
    /// were persisted.
    /// </summary>
    PlatformWriteFailed = 5,

    /// <summary>
    /// An unexpected exception was thrown during the write. The exception is
    /// available on <see cref="Kebechet.Types.Health.Models.Result.ErrorException"/>.
    /// </summary>
    UnexpectedException = 6,

    /// <summary>
    /// The caller's cancellation token fired while the operation waited for its permission request.
    /// </summary>
    Cancelled = 7,

    /// <summary>
    /// The health platform is there, but it has no such data type, or this version of it doesn't yet. Nothing was
    /// written. The status of its permission is <see cref="HealthPermissionStatus.Unavailable"/>.
    /// </summary>
    DataTypeNotSupported = 8,
}
