using Android.Content;
using AndroidX.Activity;
using AndroidX.Activity.Result;
using AndroidX.Health.Connect.Client;
using AndroidX.Lifecycle;
using Java.Time;
using Java.Util;
using Kebechet.Types.Health.Constants;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Enums.Errors;
using Kebechet.Types.Health.Extensions;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;
using Maui.Health.Platforms.Android;
using Maui.Health.Platforms.Android.Callbacks;
using Maui.Health.Platforms.Android.Enums;
using Maui.Health.Platforms.Android.Extensions;
using Maui.Health.Platforms.Android.Helpers;
using Microsoft.Extensions.Logging;
using static Maui.Health.Platforms.Android.AndroidConstant;

namespace Maui.Health.Services;

public partial class HealthService : IHealthService
{
    private Result<SdkStatus> _sdkStatus => _applicationContext.CheckSdkAvailability();
    public partial bool IsSupported => _sdkStatus.IsSuccess;

    private Context _activityContext => Platform.CurrentActivity ??
        throw new Exception("Current activity is null");

    /// <summary>
    /// Status queries and reads need no activity, so they keep working while none is current: during start-up, from a
    /// background task, or between two activities. Only the permission screen has to be launched from an activity.
    /// </summary>
    private static Context _applicationContext => Platform.AppContext;

    private IHealthConnectClient _healthConnectClient => HealthConnectClient.GetOrCreate(_applicationContext);

    private async partial Task<RequestPermissionResult> RequestPermissionsInternal(IList<HealthPermissionDto> healthPermissions, bool canRequestFullHistoryPermission, bool canRequestBackgroundReadPermission)
    {
        try
        {
            var sdkCheckResult = _sdkStatus;
            if (!sdkCheckResult.IsSuccess)
            {
                if (sdkCheckResult.Error == SdkStatus.SdkUnavailableProviderUpdateRequired)
                {
                    return new()
                    {
                        Error = RequestPermissionError.SdkUnavailableProviderUpdateRequired
                    };
                }

                return new()
                {
                    Error = RequestPermissionError.SdkUnavailable
                };
            }

            var permissionsToGrant = healthPermissions
                .Where(healthPermission => _healthConnectClient.IsDataTypeSupported(healthPermission.HealthDataType))
                .SelectMany(healthPermission => healthPermission.ToStrings())
                .ToList();

            // Both extras are gated on the device feature rather than requested unconditionally: on a Health
            // Connect version that does not know a permission, asking for it puts a string into the request the
            // user can never satisfy, which leaves missingPermissions non-empty forever and re-opens the system
            // dialog on every call.
            //https://developer.android.com/health-and-fitness/guides/health-connect/plan/data-types#alpha10
            var isFullHistoryReadRequested = canRequestFullHistoryPermission && _healthConnectClient.IsHealthDataHistorySupported();
            if (isFullHistoryReadRequested)
            {
                permissionsToGrant.Add(AndroidConstant.FullHistoryReadPermission);
            }

            var isBackgroundReadRequested = canRequestBackgroundReadPermission && _healthConnectClient.IsBackgroundReadSupported();
            if (isBackgroundReadRequested)
            {
                permissionsToGrant.Add(AndroidConstant.BackgroundReadPermission);
            }

            var grantedPermissions = await _healthConnectClient.GetGrantedPermissions();
            if (grantedPermissions is null)
            {
                return new()
                {
                    Error = RequestPermissionError.ProblemWhileFetchingAlreadyGrantedPermissions
                };
            }

            // Capture pre-call state to detect whether this request is a FRESH grant
            // (no health permission held beforehand). The single-anchor first-grant timestamp
            // is only set when we observe that transition, matching Health Connect's
            // "30 days prior to when any permission was first granted" rule:
            // https://developer.android.com/health-and-fitness/guides/health-connect/develop/read-data#read-data-older-than-30-days
            var hadAnyHealthPermissionBefore = grantedPermissions
                .Any(p => p.StartsWith(AndroidConstant.HealthPermissionPrefix, StringComparison.Ordinal));

            var missingPermissions = permissionsToGrant
                .Where(permission => !grantedPermissions.Contains(permission))
                .ToList();

            var (newlyGrantedPermissions, isPermissionScreenShown) = await PermissionRequestSequence.Run(
                missingPermissions,
                grantedPermissions,
                LaunchPermissionRequest);

            // If we transitioned from "no health permission" to "at least one granted",
            // record the first-grant anchor. The platform doesn't expose this value and
            // it drives the 30-day historical read window for all subsequent reads.
            // The platform's anchor is set by any successful grant, even if our caller
            // didn't get everything asked.
            // Spec: https://developer.android.com/health-and-fitness/guides/health-connect/develop/read-data#read-data-older-than-30-days
            if (!hadAnyHealthPermissionBefore
                && newlyGrantedPermissions.Any(p => p.StartsWith(AndroidConstant.HealthPermissionPrefix, StringComparison.Ordinal)))
            {
                Preferences.Default.Set(AndroidConstant.FirstPermissionGrantAtKey, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            }

            return HealthConnectPermissions.ToRequestResult(
                healthPermissions,
                grantedPermissions,
                _healthConnectClient.IsDataTypeSupported,
                isFullHistoryReadRequested,
                isBackgroundReadRequested,
                isPermissionScreenShown);
        }
        catch (Exception ex)
        {
            return new()
            {
                Error = RequestPermissionError.UnexpectedException,
                ErrorException = ex
            };
        }
    }

    /// <summary>
    /// Shows Health Connect's permission screen for <paramref name="missingPermissions"/> and returns what the user
    /// granted, and whether the screen was shown at all: Android declines to ask again for a permission the user
    /// refused twice and answers at once with nothing granted, and when the app is not on screen, where nothing is
    /// launched. The current activity is read at every launch, because
    /// the one that launched an earlier screen may have been destroyed and replaced under it.
    /// </summary>
    private async Task<(HashSet<string> GrantedPermissions, bool IsPermissionScreenShown)> LaunchPermissionRequest(List<string> missingPermissions)
    {
        var activity = (ComponentActivity)_activityContext;

        // Android blocks a screen launched from an app that is not on screen, yet leaves the blocked screen in the
        // app's task: it comes up over the app on the next Back, and until it is answered every launch from this
        // activity returns at once without a screen. So nothing is launched from an activity that is not started.
        // https://developer.android.com/guide/components/activities/background-starts
        if (!activity.Lifecycle.CurrentState.IsAtLeast(Lifecycle.State.Started))
        {
            var grantedPermissionsWhileNotOnScreen = await _healthConnectClient.GetGrantedPermissions() ?? [];

            return (grantedPermissionsWhileNotOnScreen, false);
        }

        var key = Guid.NewGuid().ToString();
        var requestPermissionActivityContract = PermissionController.CreateRequestPermissionResultContract();
        // No cancellation: the screen cannot be withdrawn, so the request waits for the user's answer.
        var callback = new AndroidActivityResultCallback<ISet>(CancellationToken.None);
        var screenTracker = new PermissionScreenTracker(PermissionScreenTracker.AnswerGracePeriod);
        var permissionScreenObserver = new PermissionScreenObserver(activity, screenTracker);

        ActivityResultLauncher? launcher = null;
        activity.Application?.RegisterActivityLifecycleCallbacks(permissionScreenObserver);
        try
        {
            launcher = activity.ActivityResultRegistry.Register(key, requestPermissionActivityContract, callback);
            launcher.Launch(new HashSet(missingPermissions));
            screenTracker.OnLaunched(PermissionScreenTracker.LaunchWindow);

            // The screen may only pause the activity, never stop it, so the task's top activity is watched as well.
            using var stopWatchingTopActivity = new CancellationTokenSource();
            var taskId = activity.TaskId;
            var topActivityWatch = Task.Run(() => PermissionScreenTopActivityWatcher.Watch(screenTracker, taskId, stopWatchingTopActivity.Token));
            ISet? newlyGrantedPermissions;
            try
            {
                newlyGrantedPermissions = await PermissionScreenWait.WaitForAnswer(callback.Task, screenTracker);
            }
            finally
            {
                stopWatchingTopActivity.Cancel();
            }

            await topActivityWatch;

            // Health Connect itself tells what is granted now. The answer is missing when the activity was destroyed
            // under the screen or the answer was lost, so it is used only when Health Connect cannot be asked.
            var answeredPermissionNames = newlyGrantedPermissions?
                .ToList()
                .Select(p => p?.ToString())
                .OfType<string>()
                .ToHashSet() ?? [];
            var grantedPermissionNames = await _healthConnectClient.GetGrantedPermissions() ?? answeredPermissionNames;

            return (grantedPermissionNames, screenTracker.IsPermissionScreenShown);
        }
        finally
        {
            launcher?.Unregister();
            activity.Application?.UnregisterActivityLifecycleCallbacks(permissionScreenObserver);
        }
    }

    public async partial Task<IList<HealthPermissionStatusResult>> GetPermissionStatuses(IList<HealthPermissionDto> permissions, CancellationToken cancellationToken)
    {
        try
        {
            if (!IsSupported)
            {
                return PermissionStatuses.ToUnavailable(permissions);
            }

            var grantedPermissions = await _healthConnectClient.GetGrantedPermissions();
            if (grantedPermissions is null)
            {
                return PermissionStatuses.ToUnavailable(permissions);
            }

            return HealthConnectPermissions.ToStatuses(permissions, grantedPermissions, _healthConnectClient.IsDataTypeSupported);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "{OperationName} could not read the permission statuses", nameof(GetPermissionStatuses));
            return PermissionStatuses.ToUnavailable(permissions);
        }
    }

    //https://github.com/Kebechet/Maui.Health/pull/8/files
    //Split to `public partial` and `private async` method because of trimmer/linker issue
    public partial Task<HealthDataReadResult<TDto>> GetHealthData<TDto>(HealthTimeRange timeRange, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        return GetHealthDataInternal<TDto>(timeRange, shouldCheckPermissions, cancellationToken);
    }

    private async Task<HealthDataReadResult<TDto>> GetHealthDataInternal<TDto>(HealthTimeRange timeRange, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        var operationName = $"{nameof(GetHealthData)}<{typeof(TDto).Name}>";
        try
        {
            _logger.LogInformation("Android GetHealthDataAsync<{DtoName}>: StartTime: {StartTime}, EndTime: {EndTime}",
                typeof(TDto).Name, timeRange.StartTime, timeRange.EndTime);

            if (!_sdkStatus.IsSuccess)
            {
                return new HealthDataReadResult<TDto>
                {
                    Error = ReadHealthDataError.SdkUnavailable,
                    ErrorException = new InvalidOperationException("Health Connect SDK is not available."),
                };
            }

            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!_healthConnectClient.IsDataTypeSupported(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<HealthDataReadResult<TDto>>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var requestPermissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (requestPermissionResult.IsError)
                {
                    return PermissionRequestErrors.ToReadResult<HealthDataReadResult<TDto>>(requestPermissionResult);
                }
            }

            var recordClass = healthDataType.ToKotlinClass();

            var response = await _healthConnectClient.ReadHealthRecords(recordClass, timeRange);
            if (response is null)
            {
                return new HealthDataReadResult<TDto>
                {
                    ErrorException = new InvalidOperationException(
                        $"Health Connect read returned null for {typeof(TDto).Name}."),
                };
            }

            if (BackgroundRead.IsReadPossiblyIncomplete(_healthConnectClient))
            {
                return BackgroundRead.ToRefusedResult<HealthDataReadResult<TDto>>(_logger, operationName);
            }

            var results = response.Records.ToDtoList<TDto>();

            _logger.LogInformation("Found {Count} {DtoName} records", results.Count, typeof(TDto).Name);
            return new HealthDataReadResult<TDto> { Records = results };
        }
        catch (Exception ex) when (BackgroundRead.IsRefusal(ex))
        {
            return BackgroundRead.ToRefusedResult<HealthDataReadResult<TDto>>(_logger, operationName, ex);
        }
        catch (Exception ex) when (ex.IsReadPermissionRefusal())
        {
            _logger.LogInformation(ex, "{Operation} returned {Error}", operationName, ReadHealthDataError.PermissionDenied);
            return new HealthDataReadResult<TDto>
            {
                Error = ReadHealthDataError.PermissionDenied,
                ErrorException = ex,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching health data for {DtoName}", typeof(TDto).Name);
            return new HealthDataReadResult<TDto> { ErrorException = ex };
        }
    }

    //https://github.com/Kebechet/Maui.Health/pull/8/files
    //Split to `public partial` and `private async` method because of trimmer/linker issue
    public partial Task<WriteHealthDataResult> WriteHealthData<TDto>(IList<TDto> items, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : IHealthWritable
    {
        return WriteHealthDataInternal(items, shouldCheckPermissions, cancellationToken);
    }

    private async Task<WriteHealthDataResult> WriteHealthDataInternal<TDto>(IList<TDto> items, bool shouldCheckPermissions, CancellationToken cancellationToken) where TDto : IHealthWritable
    {
        try
        {
            var sdkCheckResult = _sdkStatus;
            if (!sdkCheckResult.IsSuccess)
            {
                return new WriteHealthDataResult { Error = WriteHealthDataError.SdkUnavailable };
            }

            var healthDataType = MetricDtoExtensions.GetWriteHealthDataType<TDto>();
            if (!_healthConnectClient.IsDataTypeSupported(healthDataType))
            {
                return new WriteHealthDataResult { Error = WriteHealthDataError.DataTypeNotSupported };
            }

            if (shouldCheckPermissions)
            {
                var requiredPermission = MetricDtoExtensions.GetRequiredWritePermission<TDto>();
                var requestPermissionResult = await RequestPermissions([requiredPermission], cancellationToken: cancellationToken);
                if (requestPermissionResult.IsError)
                {
                    return new WriteHealthDataResult
                    {
                        Error = PermissionRequestErrors.ToWriteError(requestPermissionResult.Error),
                        ErrorException = requestPermissionResult.ErrorException,
                    };
                }
            }

            var records = new List<Java.Lang.Object>();
            foreach (var item in items)
            {
                var record = item.ToAndroidRecord();
                if (record is null)
                {
                    _logger.LogWarning("Failed to convert {DtoName} to Android record", typeof(TDto).Name);
                    return new WriteHealthDataResult { Error = WriteHealthDataError.DtoConversionFailed };
                }

                records.Add(record);
            }

            var recordIds = await _healthConnectClient.InsertRecordsWithIds(records);
            if (recordIds is null)
            {
                _logger.LogWarning("Failed to insert {Count} {DtoName} records", records.Count, typeof(TDto).Name);
                return new WriteHealthDataResult { Error = WriteHealthDataError.PlatformWriteFailed };
            }

            _logger.LogInformation("Successfully wrote {Count} {DtoName} records", records.Count, typeof(TDto).Name);
            return new WriteHealthDataResult { RecordIds = recordIds };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error writing health data for {DtoName}", typeof(TDto).Name);
            return new WriteHealthDataResult
            {
                Error = WriteHealthDataError.UnexpectedException,
                ErrorException = ex,
            };
        }
    }

    //https://github.com/Kebechet/Maui.Health/pull/8/files
    //Split to `public partial` and `private async` method because of trimmer/linker issue
    public partial Task<UpdateHealthDataResult> UpdateHealthData<TDto>(string recordId, TDto item, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : IHealthWritable
    {
        return UpdateHealthDataInternal(recordId, item, shouldCheckPermissions, cancellationToken);
    }

    private async Task<UpdateHealthDataResult> UpdateHealthDataInternal<TDto>(string recordId, TDto item, bool shouldCheckPermissions, CancellationToken cancellationToken) where TDto : IHealthWritable
    {
        try
        {
            var sdkCheckResult = _sdkStatus;
            if (!sdkCheckResult.IsSuccess)
            {
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.SdkUnavailable };
            }

            var healthDataType = MetricDtoExtensions.GetWriteHealthDataType<TDto>();
            if (!_healthConnectClient.IsDataTypeSupported(healthDataType))
            {
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.DataTypeNotSupported };
            }

            if (shouldCheckPermissions)
            {
                var requiredPermission = MetricDtoExtensions.GetRequiredWritePermission<TDto>();
                var requestPermissionResult = await RequestPermissions([requiredPermission], cancellationToken: cancellationToken);
                if (requestPermissionResult.IsError)
                {
                    return new UpdateHealthDataResult
                    {
                        Error = PermissionRequestErrors.ToUpdateError(requestPermissionResult.Error),
                        ErrorException = requestPermissionResult.ErrorException,
                    };
                }
            }

            if (item is HeartRateWriteData && !OperatingSystem.IsAndroidVersionAtLeast(BackgroundRead.SystemHealthConnectApiLevel))
            {
                return await ReplaceRecord(recordId, item);
            }

            // Pass recordId so the converter stamps Metadata.ManualEntryWithId(recordId) onto
            // the record; Health Connect's updateRecords requires records to carry their target
            // ID in their metadata.
            var record = item.ToAndroidRecord(recordId);
            if (record is null)
            {
                _logger.LogWarning("Failed to convert {DtoName} to Android record", typeof(TDto).Name);
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.DtoConversionFailed };
            }

            var wasUpdated = await _healthConnectClient.UpdateRecords([record]);
            if (!wasUpdated)
            {
                _logger.LogWarning("Failed to update {DtoName} record {RecordId}", typeof(TDto).Name, recordId);
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.PlatformUpdateFailed };
            }

            _logger.LogInformation("Successfully updated {DtoName} record {RecordId}", typeof(TDto).Name, recordId);
            // Android preserves the record ID on in-place update.
            return new UpdateHealthDataResult { RecordId = recordId };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating health data for {DtoName} record {RecordId}", typeof(TDto).Name, recordId);
            return new UpdateHealthDataResult
            {
                Error = UpdateHealthDataError.UnexpectedException,
                ErrorException = ex,
            };
        }
    }

    /// <summary>
    /// Updates a record by writing a new one and deleting the old one. The Health Connect app of Android 13 and lower
    /// does not replace the values of a series record on an update: it adds the new ones to the old ones.
    /// </summary>
    private async Task<UpdateHealthDataResult> ReplaceRecord<TDto>(string recordId, TDto item)
        where TDto : IHealthWritable
    {
        var record = item.ToAndroidRecord();
        if (record is null)
        {
            _logger.LogWarning("Failed to convert {DtoName} to Android record", typeof(TDto).Name);
            return new UpdateHealthDataResult { Error = UpdateHealthDataError.DtoConversionFailed };
        }

        var newRecordIds = await _healthConnectClient.InsertRecordsWithIds([record]);
        if (newRecordIds is null || !newRecordIds.Any())
        {
            _logger.LogWarning("Failed to update {DtoName} record {RecordId}", typeof(TDto).Name, recordId);
            return new UpdateHealthDataResult { Error = UpdateHealthDataError.PlatformUpdateFailed };
        }

        var newRecordId = newRecordIds.First();
        var recordClass = MetricDtoExtensions.GetWriteHealthDataType<TDto>().ToKotlinClass();

        var isOldRecordDeleted = await _healthConnectClient.DeleteRecord(recordClass, recordId);
        if (!isOldRecordDeleted)
        {
            await _healthConnectClient.DeleteRecord(recordClass, newRecordId);
            _logger.LogWarning("Failed to update {DtoName} record {RecordId}", typeof(TDto).Name, recordId);
            return new UpdateHealthDataResult { Error = UpdateHealthDataError.PlatformUpdateFailed };
        }

        _logger.LogInformation("Successfully updated {DtoName} record (old={OldId}, new={NewId})", typeof(TDto).Name, recordId, newRecordId);
        return new UpdateHealthDataResult { RecordId = newRecordId };
    }

    //https://github.com/Kebechet/Maui.Health/pull/8/files
    //Split to `public partial` and `private async` method because of trimmer/linker issue
    public partial Task<HealthRecordReadResult<TDto>> GetHealthRecord<TDto>(string id, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        return GetHealthRecordInternal<TDto>(id, shouldCheckPermissions, cancellationToken);
    }

    private async Task<HealthRecordReadResult<TDto>> GetHealthRecordInternal<TDto>(string id, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        var operationName = $"{nameof(GetHealthRecord)}<{typeof(TDto).Name}>";
        try
        {
            if (!_sdkStatus.IsSuccess)
            {
                return new HealthRecordReadResult<TDto>
                {
                    Error = ReadHealthDataError.SdkUnavailable,
                    ErrorException = new InvalidOperationException("Health Connect SDK is not available."),
                };
            }

            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!_healthConnectClient.IsDataTypeSupported(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<HealthRecordReadResult<TDto>>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var requestPermissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (requestPermissionResult.IsError)
                {
                    return PermissionRequestErrors.ToReadResult<HealthRecordReadResult<TDto>>(requestPermissionResult);
                }
            }

            var recordClass = healthDataType.ToKotlinClass();

            var record = await _healthConnectClient.ReadHealthRecord(recordClass, id);

            // Null Record on success = platform confirmed no such record (not an error).
            return new HealthRecordReadResult<TDto> { Record = record?.ToDto<TDto>() };
        }
        catch (Exception ex) when (BackgroundRead.IsRefusal(ex))
        {
            return BackgroundRead.ToRefusedResult<HealthRecordReadResult<TDto>>(_logger, operationName, ex);
        }
        catch (Exception ex) when (ex.IsReadPermissionRefusal())
        {
            _logger.LogInformation(ex, "{Operation} returned {Error}", operationName, ReadHealthDataError.PermissionDenied);
            return new HealthRecordReadResult<TDto>
            {
                Error = ReadHealthDataError.PermissionDenied,
                ErrorException = ex,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching health record {Id} for {DtoName}", id, typeof(TDto).Name);
            return new HealthRecordReadResult<TDto> { ErrorException = ex };
        }
    }

    //https://github.com/Kebechet/Maui.Health/pull/8/files
    //Split to `public partial` and `private async` method because of trimmer/linker issue
    public partial Task<bool> DeleteHealthData<TDto>(string id, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        return DeleteHealthDataInternal<TDto>(id, shouldCheckPermissions, cancellationToken);
    }

    private async Task<bool> DeleteHealthDataInternal<TDto>(string id, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        try
        {
            if (!_sdkStatus.IsSuccess)
            {
                return false;
            }

            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!_healthConnectClient.IsDataTypeSupported(healthDataType))
            {
                return false;
            }

            if (shouldCheckPermissions)
            {
                var readPermission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var writePermission = new HealthPermissionDto
                {
                    HealthDataType = readPermission.HealthDataType,
                    PermissionType = PermissionType.Write
                };
                var requestPermissionResult = await RequestPermissions([writePermission], cancellationToken: cancellationToken);
                if (requestPermissionResult.IsError)
                {
                    return false;
                }
            }

            var recordClass = healthDataType.ToKotlinClass();

            var isDeleted = await _healthConnectClient.DeleteRecord(recordClass, id);

            if (isDeleted)
            {
                _logger.LogInformation("Successfully deleted {DtoName} record {Id}", typeof(TDto).Name, id);
            }
            else
            {
                _logger.LogWarning("Failed to delete {DtoName} record {Id}", typeof(TDto).Name, id);
            }

            return isDeleted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting {DtoName} record {Id}", typeof(TDto).Name, id);
            return false;
        }
    }

    //https://github.com/Kebechet/Maui.Health/pull/8/files
    //Split to `public partial` and `private async` method because of trimmer/linker issue
    public partial Task<AggregatedReadResult> GetAggregatedHealthData<TDto>(HealthTimeRange timeRange, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        return GetAggregatedHealthDataInternal<TDto>(timeRange, shouldCheckPermissions, cancellationToken);
    }

    private async Task<AggregatedReadResult> GetAggregatedHealthDataInternal<TDto>(HealthTimeRange timeRange, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        var operationName = $"{nameof(GetAggregatedHealthData)}<{typeof(TDto).Name}>";
        try
        {
            if (!_sdkStatus.IsSuccess)
            {
                return new AggregatedReadResult
                {
                    Error = ReadHealthDataError.SdkUnavailable,
                    ErrorException = new InvalidOperationException("Health Connect SDK is not available."),
                };
            }

            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!_healthConnectClient.IsDataTypeSupported(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<AggregatedReadResult>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var requestPermissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (requestPermissionResult.IsError)
                {
                    return PermissionRequestErrors.ToReadResult<AggregatedReadResult>(requestPermissionResult);
                }
            }

            var (recordClassName, metricFieldName, unit) = GetAggregateMetricInfo(healthDataType);
            if (recordClassName is null || metricFieldName is null)
            {
                _logger.LogWarning("Aggregation not supported for {DtoName}", typeof(TDto).Name);
                // Type-not-supported is an API shape mismatch, not a transient platform error —
                // surface it explicitly so callers don't silently skip the type.
                return new AggregatedReadResult
                {
                    ErrorException = new NotSupportedException($"Aggregation is not supported for {typeof(TDto).Name}."),
                };
            }

            var (result, dataOrigins) = await _healthConnectClient.AggregateHealthRecords(recordClassName, metricFieldName, timeRange);
            if (result is null)
            {
                // Platform confirmed no data in the window — success with Aggregate=null.
                _logger.LogInformation("No aggregate data found for {DtoName}", typeof(TDto).Name);
                return new AggregatedReadResult { Aggregate = null };
            }

            var numericValue = result.ExtractAggregateNumber();

            _logger.LogInformation("Aggregated {DtoName}: {Value}", typeof(TDto).Name, numericValue);

            return new AggregatedReadResult
            {
                Aggregate = new AggregatedResult
                {
                    StartTime = timeRange.StartTime,
                    EndTime = timeRange.EndTime,
                    Value = numericValue,
                    Unit = unit,
                    DataType = healthDataType,
                    DataSdk = HealthDataSdk.GoogleHealthConnect,
                    DataOrigins = dataOrigins,
                },
            };
        }
        catch (Exception ex) when (BackgroundRead.IsRefusal(ex))
        {
            return BackgroundRead.ToRefusedResult<AggregatedReadResult>(_logger, operationName, ex);
        }
        catch (Exception ex) when (ex.IsReadPermissionRefusal())
        {
            _logger.LogInformation(ex, "{Operation} returned {Error}", operationName, ReadHealthDataError.PermissionDenied);
            return new AggregatedReadResult
            {
                Error = ReadHealthDataError.PermissionDenied,
                ErrorException = ex,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error aggregating health data for {DtoName}", typeof(TDto).Name);
            return new AggregatedReadResult { ErrorException = ex };
        }
    }

    //https://github.com/Kebechet/Maui.Health/pull/8/files
    //Split to `public partial` and `private async` method because of trimmer/linker issue
    public partial Task<AggregatedIntervalReadResult> GetAggregatedHealthDataByInterval<TDto>(HealthTimeRange timeRange, TimeSpan interval, TimeZoneInfo timeZone, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        return GetAggregatedHealthDataByIntervalInternal<TDto>(timeRange, interval, timeZone, shouldCheckPermissions, cancellationToken);
    }

    public partial Task<AggregatedIntervalReadResult> GetAggregatedHealthDataByCalendarPeriod<TDto>(HealthTimeRange timeRange, CalendarUnit unit, int count, TimeZoneInfo timeZone, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        return GetAggregatedHealthDataByCalendarPeriodInternal<TDto>(timeRange, unit, count, timeZone, shouldCheckPermissions, cancellationToken);
    }

    /// <summary>
    /// Undocumented Health Connect ceiling on aggregation bucket / group count per call. Surfaces
    /// as <c>IllegalArgumentException: Number of buckets must not exceed 5000</c> for
    /// <c>aggregateGroupByDuration</c> and <c>...Number of groups must not exceed 5000</c> for
    /// <c>aggregateGroupByPeriod</c>. AOSP:
    /// https://cs.android.com/android/platform/superproject/main/+/main:packages/modules/HealthFitness/framework/java/android/health/connect/aggregate/AggregateRecordsRequest.java
    /// </summary>
    private const int HealthConnectMaxBucketsPerCall = 5000;

    /// <summary>
    /// One bucket of headroom for the period-dispatch path, where DST drift can push a
    /// fixed-time chunk one calendar day past the ceiling. See
    /// <c>HealthTimeRangeChunkingTests.SplitIntoChunks_FiveThousandDayChunk_Overflows5000CalendarDaysInDstZone</c>.
    /// </summary>
    private const int SafeChunkBucketCount = HealthConnectMaxBucketsPerCall - 1;

    private async Task<AggregatedIntervalReadResult> GetAggregatedHealthDataByIntervalInternal<TDto>(HealthTimeRange timeRange, TimeSpan interval, TimeZoneInfo timeZone, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        var operationName = $"{nameof(GetAggregatedHealthDataByInterval)}<{typeof(TDto).Name}>";
        try
        {
            if (!_sdkStatus.IsSuccess)
            {
                return new AggregatedIntervalReadResult
                {
                    Error = ReadHealthDataError.SdkUnavailable,
                    ErrorException = new InvalidOperationException("Health Connect SDK is not available."),
                };
            }

            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!_healthConnectClient.IsDataTypeSupported(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<AggregatedIntervalReadResult>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var requestPermissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (requestPermissionResult.IsError)
                {
                    return PermissionRequestErrors.ToReadResult<AggregatedIntervalReadResult>(requestPermissionResult);
                }
            }

            var (recordClassName, metricFieldName, unit) = GetAggregateMetricInfo(healthDataType);
            if (recordClassName is null || metricFieldName is null)
            {
                _logger.LogWarning("Interval aggregation not supported for {DtoName}", typeof(TDto).Name);
                return new AggregatedIntervalReadResult
                {
                    ErrorException = new NotSupportedException($"Interval aggregation is not supported for {typeof(TDto).Name}."),
                };
            }

            // Snap the start instant to the calendar-day boundary in `timeZone` so the chunked
            // sub-calls (and thus aggregateGroupByDuration's bucket boundaries) anchor to local
            // midnight instead of the caller's StartTime time-of-day. Without this every bucket
            // would start at e.g. 22:39 local — drifting "May 1" rows to actually cover
            // 22:39 May 1 → 22:39 May 2 local. SplitIntoChunks walks forward from StartTime, so
            // snapping the source range first cascades correctly into every chunk.
            var alignedTimeRange = HealthTimeRange.FromDateTimeOffset(
                timeRange.StartTime.SnapToCalendarDayStart(timeZone),
                timeRange.EndTime);

            // Wide windows are split into ≤5000-bucket sub-calls so the platform never sees a
            // request that would trip its bucket ceiling. Concatenating the per-chunk results in
            // order produces the same bucket sequence the un-chunked call would have returned.
            var chunks = alignedTimeRange.SplitIntoChunks(interval, SafeChunkBucketCount);
            var buckets = new List<AggregatedResult>();

            // Dispatch: whole-day-multiple intervals route through aggregateGroupByPeriod so
            // bucket boundaries land on local-midnight in `timeZone` even across DST transitions
            // (a "May 1" bucket spans 23 / 24 / 25 wall-clock hours as appropriate, never the
            // 1-hour drift the fixed-Duration path would accumulate after spring-forward).
            // Sub-day intervals (1h, 15min, etc.) keep the Duration path because Period only
            // supports day/week/month/year units.
            if (interval.TryGetWholeDayCount(out var days))
            {
                using var period = Period.OfDays(days)!;
                foreach (var chunk in chunks)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var chunkBuckets = await _healthConnectClient.AggregateHealthRecordsByPeriod(
                        recordClassName, metricFieldName, chunk, period, timeZone, healthDataType, unit);
                    buckets.AddRange(chunkBuckets);
                }
            }
            else
            {
                foreach (var chunk in chunks)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var chunkBuckets = await _healthConnectClient.AggregateHealthRecordsByDuration(
                        recordClassName, metricFieldName, chunk, interval, healthDataType, unit);
                    buckets.AddRange(chunkBuckets);
                }
            }

            _logger.LogInformation("Found {Count} interval buckets for {DtoName}", buckets.Count, typeof(TDto).Name);
            return new AggregatedIntervalReadResult { Buckets = buckets };
        }
        catch (Exception ex) when (BackgroundRead.IsRefusal(ex))
        {
            return BackgroundRead.ToRefusedResult<AggregatedIntervalReadResult>(_logger, operationName, ex);
        }
        catch (Exception ex) when (ex.IsReadPermissionRefusal())
        {
            _logger.LogInformation(ex, "{Operation} returned {Error}", operationName, ReadHealthDataError.PermissionDenied);
            return new AggregatedIntervalReadResult
            {
                Error = ReadHealthDataError.PermissionDenied,
                ErrorException = ex,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error aggregating health data by interval for {DtoName}", typeof(TDto).Name);
            return new AggregatedIntervalReadResult { ErrorException = ex };
        }
    }

    private async Task<AggregatedIntervalReadResult> GetAggregatedHealthDataByCalendarPeriodInternal<TDto>(HealthTimeRange timeRange, CalendarUnit unit, int count, TimeZoneInfo timeZone, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        if (count <= 0)
        {
            return new AggregatedIntervalReadResult
            {
                ErrorException = new ArgumentOutOfRangeException(nameof(count), count, "Count must be greater than zero."),
            };
        }

        var operationName = $"{nameof(GetAggregatedHealthDataByCalendarPeriod)}<{typeof(TDto).Name}>";
        try
        {
            if (!_sdkStatus.IsSuccess)
            {
                return new AggregatedIntervalReadResult
                {
                    Error = ReadHealthDataError.SdkUnavailable,
                    ErrorException = new InvalidOperationException("Health Connect SDK is not available."),
                };
            }

            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!_healthConnectClient.IsDataTypeSupported(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<AggregatedIntervalReadResult>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var requestPermissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (requestPermissionResult.IsError)
                {
                    return PermissionRequestErrors.ToReadResult<AggregatedIntervalReadResult>(requestPermissionResult);
                }
            }

            var (recordClassName, metricFieldName, hcUnit) = GetAggregateMetricInfo(healthDataType);
            if (recordClassName is null || metricFieldName is null)
            {
                _logger.LogWarning("Calendar-period aggregation not supported for {DtoName}", typeof(TDto).Name);
                return new AggregatedIntervalReadResult
                {
                    ErrorException = new NotSupportedException($"Calendar-period aggregation is not supported for {typeof(TDto).Name}."),
                };
            }

            // Period factories from java.time produce calendar-aware bucket boundaries when fed
            // to aggregateGroupByPeriod. Months and years can't be expressed via TimeSpan because
            // they have variable length (28-31 days; 365/366 days) — that's the whole reason for
            // having this method alongside GetAggregatedHealthDataByInterval.
            using var period = unit switch
            {
                CalendarUnit.Day => Period.OfDays(count)!,
                CalendarUnit.Week => Period.OfWeeks(count)!,
                CalendarUnit.Month => Period.OfMonths(count)!,
                CalendarUnit.Year => Period.OfYears(count)!,
                _ => throw new NotImplementedException($"{nameof(GetAggregatedHealthDataByCalendarPeriod)} has no handler for {nameof(CalendarUnit)}.{unit}."),
            };

            var buckets = await _healthConnectClient.AggregateHealthRecordsByPeriod(
                recordClassName, metricFieldName, timeRange, period, timeZone, healthDataType, hcUnit);

            _logger.LogInformation("Found {Count} calendar-period buckets for {DtoName}", buckets.Count, typeof(TDto).Name);
            return new AggregatedIntervalReadResult { Buckets = buckets };
        }
        catch (Exception ex) when (BackgroundRead.IsRefusal(ex))
        {
            return BackgroundRead.ToRefusedResult<AggregatedIntervalReadResult>(_logger, operationName, ex);
        }
        catch (Exception ex) when (ex.IsReadPermissionRefusal())
        {
            _logger.LogInformation(ex, "{Operation} returned {Error}", operationName, ReadHealthDataError.PermissionDenied);
            return new AggregatedIntervalReadResult
            {
                Error = ReadHealthDataError.PermissionDenied,
                ErrorException = ex,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error aggregating health data by calendar period for {DtoName}", typeof(TDto).Name);
            return new AggregatedIntervalReadResult { ErrorException = ex };
        }
    }

    public async partial Task<ChangesTokenResult> GetChangesToken(IList<HealthDataType> dataTypes, CancellationToken cancellationToken)
    {
        try
        {
            if (!_sdkStatus.IsSuccess)
            {
                return new ChangesTokenResult
                {
                    ErrorException = new InvalidOperationException("Health Connect SDK is not available."),
                };
            }

            // Request read permissions for all requested data types
            var permissions = dataTypes
                .Select(dt => new HealthPermissionDto { HealthDataType = dt, PermissionType = PermissionType.Read })
                .ToList();

            var requestPermissionResult = await RequestPermissions(permissions, cancellationToken: cancellationToken);
            if (requestPermissionResult.IsError)
            {
                return new ChangesTokenResult
                {
                    ErrorException = requestPermissionResult.ErrorException
                        ?? new InvalidOperationException($"Permission request failed: {requestPermissionResult.Error}"),
                };
            }

            var recordTypes = dataTypes
                .Select(dt => dt.ToKotlinClass())
                .ToList();

            var token = await _healthConnectClient.GetHealthChangesToken(recordTypes);
            if (token is null)
            {
                return new ChangesTokenResult
                {
                    ErrorException = new InvalidOperationException("Health Connect returned a null changes token."),
                };
            }

            _logger.LogInformation("Got changes token for {Count} data types", dataTypes.Count);
            return new ChangesTokenResult { Token = token };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting changes token");
            return new ChangesTokenResult { ErrorException = ex };
        }
    }

    public async partial Task<ChangesReadResult> GetChanges(string token, CancellationToken cancellationToken)
    {
        try
        {
            if (!_sdkStatus.IsSuccess)
            {
                return new ChangesReadResult
                {
                    ErrorException = new InvalidOperationException("Health Connect SDK is not available."),
                };
            }

            var result = await _healthConnectClient.GetHealthChanges(token);

            if (result is not null)
            {
                _logger.LogInformation("Got {Count} changes, hasMore: {HasMore}", result.Changes.Count, result.HasMore);
            }

            // Null Changes on success = token was invalid or expired (not an error per se; caller
            // should re-issue a token).
            return new ChangesReadResult { Changes = result };
        }
        catch (Exception ex) when (BackgroundRead.IsRefusal(ex))
        {
            return BackgroundRead.ToRefusedResult<ChangesReadResult>(_logger, nameof(GetChanges), ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health changes");
            return new ChangesReadResult { ErrorException = ex };
        }
    }

    /// <summary>
    /// Maps a HealthDataType to its Android aggregate metric info (record class name, metric field name, unit).
    /// </summary>
    private static (string? RecordClassName, string? MetricFieldName, string? Unit) GetAggregateMetricInfo(HealthDataType healthDataType)
    {
        return healthDataType switch
        {
            HealthDataType.Steps => (JavaReflection.StepsRecordClassName, JavaReflection.CountTotalMetricName, null),
            HealthDataType.ActiveCaloriesBurned => (JavaReflection.ActiveCaloriesBurnedRecordClassName, JavaReflection.ActiveCaloriesTotalMetricName, Units.Kilocalorie),
            HealthDataType.Hydration => (JavaReflection.HydrationRecordClassName, JavaReflection.VolumeTotalMetricName, Units.Liter),
            HealthDataType.Weight => (JavaReflection.WeightRecordClassName, JavaReflection.WeightAvgMetricName, Units.Kilogram),
            HealthDataType.HeartRate => (JavaReflection.HeartRateRecordClassName, JavaReflection.BpmAvgMetricName, Units.BeatsPerMinute),
            _ => (null, null, null)
        };
    }

    public partial void OpenStorePageOfHealthProvider()
    {
        _activityContext.OpenHealthConnectInPlayStore();
    }

    public partial Result<OpenPermissionSettingsError> OpenPermissionSettings()
    {
        try
        {
            if (!IsSupported)
            {
                return new Result<OpenPermissionSettingsError> { Error = OpenPermissionSettingsError.SdkUnavailable };
            }

            _activityContext.OpenHealthConnectPermissionSettings();
            return new Result<OpenPermissionSettingsError>();
        }
        catch (Exception ex)
        {
            return new Result<OpenPermissionSettingsError>
            {
                Error = OpenPermissionSettingsError.UnexpectedException,
                ErrorException = ex,
            };
        }
    }

    public async partial Task<DateTime> GetEarliestAccessibleDateTime(CancellationToken cancellationToken)
    {
        // Safe conservative fallback when we have no stored anchor: now - 30 days. Health Connect
        // guarantees at least that much is accessible ("30 days prior to when any permission was
        // first granted" — a fresh grant anchors at most at "now"), so this is always within the
        // readable window.
        // Spec: https://developer.android.com/health-and-fitness/guides/health-connect/develop/read-data#read-data-older-than-30-days
        var safeFallback = DateTime.UtcNow.AddDays(-HealthConnectDefaultHistoryDays);

        try
        {
            if (!_sdkStatus.IsSuccess)
            {
                return safeFallback;
            }

            var grantedPermissions = await KotlinResolver.ProcessList<Java.Lang.String>(_healthConnectClient.PermissionController.GetGrantedPermissions);
            var hasHistoryPermission = grantedPermissions?
                .ToList()
                .Any(p => p?.ToString() == FullHistoryReadPermission) ?? false;

            if (hasHistoryPermission)
            {
                // READ_HEALTH_DATA_HISTORY lifts the 30-day cap entirely. Returning the
                // HealthTimeRange floor (Unix epoch) instead of DateTime.MinValue keeps this
                // value safely round-trippable into the platform's aggregation queries — see
                // HealthTimeRange.MinSupportedStartUtc for why MinValue is unsafe.
                // https://developer.android.com/reference/kotlin/androidx/health/connect/client/permission/HealthPermission#PERMISSION_READ_HEALTH_DATA_HISTORY()
                return HealthTimeRange.MinSupportedStartUtc.UtcDateTime;
            }

            // Without the history permission: earliest accessible = firstGrantDate - 30 days.
            // The platform exposes no API to retrieve firstGrantDate (it lives in the system
            // permission service and is not readable by third-party apps), so we use the value
            // persisted by RequestPermissions when the first-grant transition was observed.
            // Spec: https://developer.android.com/health-and-fitness/guides/health-connect/develop/read-data#read-data-older-than-30-days
            var firstGrantMs = Preferences.Default.Get<long>(AndroidConstant.FirstPermissionGrantAtKey, 0L);
            if (firstGrantMs == 0L)
            {
                // No anchor persisted — pre-tracking install, or permissions were never granted
                // through this library version. Safe fallback keeps us inside the 30-day window.
                return safeFallback;
            }

            var firstGrantUtc = DateTimeOffset.FromUnixTimeMilliseconds(firstGrantMs).UtcDateTime;
            return firstGrantUtc.AddDays(-HealthConnectDefaultHistoryDays);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error determining earliest accessible DateTime; using safe fallback of UtcNow - {Days} days", HealthConnectDefaultHistoryDays);
            return safeFallback;
        }
    }
}
