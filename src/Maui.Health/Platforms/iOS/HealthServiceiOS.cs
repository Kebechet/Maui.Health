using System.Runtime.Versioning;
using System.Text.Json;
using Foundation;
using HealthKit;
using Kebechet.Types.Health.Constants;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Enums.Errors;
using Kebechet.Types.Health.Extensions;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;
using Maui.Health.Constants;
using Maui.Health.Platforms.iOS.Extensions;
using Maui.Health.Platforms.iOS.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Platform;
using UnitsNet;

namespace Maui.Health.Services;

public partial class HealthService : IHealthService
{
    public partial bool IsSupported => HKHealthStore.IsHealthDataAvailable;
    private nuint _healthRateLimit { get; set; } = Defaults.HeartRateLimit;

    /// <inheritdoc/>
    /// <remarks>
    /// iOS has full history permission by default (canRequestFullHistoryPermission is ignored), and
    /// HealthKit reads need no separate background grant (canRequestBackgroundReadPermission is
    /// ignored) - background delivery is arranged per query type, not by a permission.
    /// </remarks>
    private async partial Task<RequestPermissionResult> RequestPermissionsInternal(
        IList<HealthPermissionDto> healthPermissions,
        bool canRequestFullHistoryPermission,
        bool canRequestBackgroundReadPermission)
    {
        if (!IsSupported)
        {
            return new RequestPermissionResult()
            {
                Error = RequestPermissionError.SdkUnavailable
            };
        }

        var readTypes = new List<HKObjectType>();
        var writeTypes = new List<HKObjectType>();

        foreach (var permission in healthPermissions)
        {
            var type = ToHKObjectType(permission.HealthDataType);
            if (type != null)
            {
                if (permission.PermissionType.HasFlag(PermissionType.Read))
                {
                    readTypes.Add(type);
                }
                // HealthKit throws for a write type that no app can write, such as the activity rings
                if (permission.PermissionType.HasFlag(PermissionType.Write) && type is HKSampleType)
                {
                    writeTypes.Add(type);
                }
            }
        }

        // HealthKit raises NSInvalidArgumentException ("Must request authorization for at least one data type", seen on
        // iOS 26.5) for a request that names no type: one made only of types it does not have, or one made of nothing.
        if (!readTypes.Any() && !writeTypes.Any())
        {
            return HealthKitPermissions.ToRequestResult(
                healthPermissions,
                HasHealthKitType,
                _ => HealthPermissionStatus.Unavailable,
                isPermissionScreenShown: false);
        }

        var nsTypesToRead = new NSSet<HKObjectType>(readTypes.ToArray());
        var nsTypesToWrite = new NSSet<HKObjectType>(writeTypes.ToArray());

        try
        {
            using var healthStore = new HKHealthStore();

            await WaitForPreviousSheetToSettle();

            // HealthKit shows its sheet only for types it has not asked about yet; asked before the request, this
            // tells whether the sheet is about to appear.
            //https://developer.apple.com/documentation/healthkit/hkhealthstore/getrequeststatusforauthorization(toshare:read:completion:)
            var isPermissionScreenShown = await GetRequestStatusForAuthorization(healthStore, nsTypesToWrite, nsTypesToRead) == HKAuthorizationRequestStatus.ShouldRequest;

            //https://developer.apple.com/documentation/healthkit/hkhealthstore/1614152-requestauthorization
            var (isSuccess, error) = await healthStore.RequestAuthorizationToShareAsync(nsTypesToWrite, nsTypesToRead);
            if (isPermissionScreenShown)
            {
                Interlocked.Exchange(ref _lastSheetCompletedAtMilliseconds, Environment.TickCount64);
            }

            if (!isSuccess)
            {
                return new RequestPermissionResult()
                {
                    Error = RequestPermissionError.ProblemWhileGrantingPermissions
                };
            }

            //https://developer.apple.com/documentation/healthkit/hkhealthstore/1614154-authorizationstatus#discussion
            //To help prevent possible leaks of sensitive health information, your app cannot determine whether or not
            //a user has granted permission to read data.If you are not given permission, it simply appears as if there
            //is no data of the requested type in the HealthKit store.If your app is given share permission but not read
            //permission, you see only the data that your app has written to the store.Data from other sources remains
            //hidden.
            return HealthKitPermissions.ToRequestResult(
                healthPermissions,
                HasHealthKitType,
                healthDataType => GetWriteStatus(healthStore, healthDataType),
                isPermissionScreenShown);
        }
        catch (Exception ex)
        {
            return new RequestPermissionResult()
            {
                Error = RequestPermissionError.UnexpectedException,
                ErrorException = ex
            };
        }
    }

    private static Task<HKAuthorizationRequestStatus> GetRequestStatusForAuthorization(HKHealthStore healthStore, NSSet<HKObjectType> typesToWrite, NSSet<HKObjectType> typesToRead)
    {
        var requestStatusSource = new TaskCompletionSource<HKAuthorizationRequestStatus>();
        healthStore.GetRequestStatusForAuthorizationToShare(
            new NSSet<HKSampleType>(typesToWrite.ToArray().OfType<HKSampleType>().ToArray()),
            typesToRead,
            (requestStatus, error) => requestStatusSource.TrySetResult(error is null
                ? requestStatus
                : HKAuthorizationRequestStatus.Unknown));

        return requestStatusSource.Task;
    }

    public partial Task<IList<HealthPermissionStatusResult>> GetPermissionStatuses(IList<HealthPermissionDto> permissions, CancellationToken cancellationToken)
    {
        IList<HealthPermissionStatusResult> permissionStatuses;
        if (!IsSupported)
        {
            permissionStatuses = PermissionStatuses.ToUnavailable(permissions);
            return Task.FromResult(permissionStatuses);
        }

        try
        {
            using var healthStore = new HKHealthStore();
            permissionStatuses = HealthKitPermissions.ToStatuses(permissions, HasHealthKitType, healthDataType => GetWriteStatus(healthStore, healthDataType));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "{OperationName} could not read the permission statuses", nameof(GetPermissionStatuses));
            permissionStatuses = PermissionStatuses.ToUnavailable(permissions);
        }

        return Task.FromResult(permissionStatuses);
    }

    private static HealthPermissionStatus GetWriteStatus(HKHealthStore healthStore, HealthDataType healthDataType)
    {
        var type = ToHKObjectType(healthDataType);
        if (type is not HKSampleType)
        {
            return HealthPermissionStatus.Unavailable;
        }

        return healthStore.GetAuthorizationStatus(type) switch
        {
            HKAuthorizationStatus.SharingAuthorized => HealthPermissionStatus.Granted,
            HKAuthorizationStatus.SharingDenied => HealthPermissionStatus.Denied,
            _ => HealthPermissionStatus.NotDetermined
        };
    }

    /// <summary>
    /// HealthKit answers a statistics query over a window without a single sample with an error instead of empty
    /// statistics. That is an empty result for the caller, as the same case is on Android, not a failure; a refused
    /// read looks the same, because HealthKit never discloses it.
    /// https://developer.apple.com/documentation/healthkit/hkerrorcode/nodata
    /// </summary>
    private static bool IsNoDataError(NSError error)
    {
        return error.Code == (nint)HKErrorCode.NoData && error.Domain.Contains("healthkit", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// When the last request that showed HealthKit's sheet completed, in <see cref="Environment.TickCount64"/> milliseconds.
    /// </summary>
    private static long _lastSheetCompletedAtMilliseconds;

    /// <summary>
    /// How long HealthKit needs after a sheet before it takes the next request. On an iPhone 11 (iOS 26.2) a second
    /// request made 1 ms or 300 ms after the first sheet was never shown and never completed, while one made 800 ms
    /// later showed its sheet.
    /// </summary>
    private static readonly TimeSpan SheetSettleDelay = TimeSpan.FromSeconds(1);

    /// <summary>
    /// HealthKit completes a request while its sheet is still going away, and ignores a request made before the sheet is
    /// gone: no sheet, no completion, and the permission gate stays held for every later request. So a request that
    /// follows a shown sheet closely waits for <see cref="SheetSettleDelay"/> to pass.
    /// </summary>
    private static async Task WaitForPreviousSheetToSettle()
    {
        var settledAtMilliseconds = Interlocked.Read(ref _lastSheetCompletedAtMilliseconds) + (long)SheetSettleDelay.TotalMilliseconds;
        var waitMilliseconds = settledAtMilliseconds - Environment.TickCount64;
        if (waitMilliseconds > 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(waitMilliseconds));
        }
    }

    private static bool HasHealthKitType(HealthDataType healthDataType)
    {
        return ToHKObjectType(healthDataType) is not null;
    }

    /// <returns>The HealthKit type, or null for a data type HealthKit has no counterpart for.</returns>
    private static HKObjectType? ToHKObjectType(HealthDataType healthDataType)
    {
        // Special handling for workout/exercise session
        if (healthDataType == HealthDataType.ExerciseSession)
        {
            return HKWorkoutType.WorkoutType;
        }

        if (healthDataType == HealthDataType.ActivityRings)
        {
            return HKObjectType.ActivitySummaryType;
        }

        return healthDataType.ToHKSampleTypeOrNull();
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
        if (!IsSupported)
        {
            return new HealthDataReadResult<TDto>
            {
                Error = ReadHealthDataError.SdkUnavailable,
                ErrorException = new InvalidOperationException("HealthKit is not available on this device."),
            };
        }

        try
        {
            _logger.LogInformation("iOS GetHealthDataAsync<{DtoName}>: StartTime: {StartTime} (Local: {LocalStart}), EndTime: {EndTime} (Local: {LocalEnd})",
                typeof(TDto).Name, timeRange.StartTime, timeRange.StartTime.LocalDateTime, timeRange.EndTime, timeRange.EndTime.LocalDateTime);

            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!HasHealthKitType(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<HealthDataReadResult<TDto>>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var permissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (!permissionResult.IsSuccess)
                {
                    return PermissionRequestErrors.ToReadResult<HealthDataReadResult<TDto>>(permissionResult);
                }
            }

            // Special handling for BloodPressureDto - split into systolic/diastolic on iOS
            //if (typeof(TDto) == typeof(BloodPressureDto))
            //{
            //    return await GetBloodPressureAsync<TDto>(from, to, cancellationToken);
            //}

            if (healthDataType == HealthDataType.SleepSession)
            {
                using var sleepStore = new HKHealthStore();
                var sleepSessions = await sleepStore.ReadSleepSessions(timeRange, cancellationToken);
                return new HealthDataReadResult<TDto> { Records = [.. sleepSessions.OfType<TDto>()] };
            }

            if (healthDataType == HealthDataType.ActivityRings)
            {
                using var ringsStore = new HKHealthStore();
                var (firstDay, lastDay) = ActivityRingDays.FromTimeRange(timeRange, TimeZoneInfo.Local);
                var activityRings = await ringsStore.ReadActivityRings(firstDay, lastDay, cancellationToken);
                return new HealthDataReadResult<TDto> { Records = [.. activityRings.OfType<TDto>()] };
            }

            var predicate = HKQuery.GetPredicateForSamples(
                timeRange.StartTime.ToNSDate(),
                timeRange.EndTime.ToNSDate(),
                HKQueryOptions.StrictStartDate
            );

            // Use HKStatisticsQuery for cumulative types (steps, calories, distance) to deduplicate
            if (IsCumulativeType<TDto>())
            {
                var quantityType = HKQuantityType.Create(healthDataType.ToHKQuantityTypeIdentifier())!;
                return await GetCumulativeHealthDataAsync<TDto>(quantityType, predicate, timeRange, healthDataType, cancellationToken);
            }

            var tcs = new TaskCompletionSource<(IReadOnlyList<HKSample> Samples, NSError? Error)>();

            // Use HKSampleQuery to get individual records (for non-cumulative types like heart rate, weight)
            var query = new HKSampleQuery(
                healthDataType.ToHKSampleType(),
                predicate,
                _healthRateLimit,
                [new NSSortDescriptor(HKSample.SortIdentifierStartDate, false)],
                (sampleQuery, results, error) => tcs.TrySetResult((results ?? [], error))
            );

            using var store = new HKHealthStore();
            using var ct = cancellationToken.Register(() =>
            {
                tcs.TrySetCanceled();
                store.StopQuery(query);
            });

            store.ExecuteQuery(query);
            var (samples, queryError) = await tcs.Task;
            if (queryError is not null)
            {
                return new HealthDataReadResult<TDto>
                {
                    ErrorException = new InvalidOperationException(
                        $"HealthKit sample query failed: {queryError.LocalizedDescription}"),
                };
            }

            var dtos = new List<TDto>();
            foreach (var sample in samples)
            {
                var dto = await sample.ToDto<TDto>(store, cancellationToken);
                if (dto is not null)
                {
                    dtos.Add(dto);
                }
            }

            _logger.LogInformation("Found {Count} {DtoName} records", dtos.Count, typeof(TDto).Name);
            return new HealthDataReadResult<TDto> { Records = dtos };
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

    private async Task<WriteHealthDataResult> WriteHealthDataInternal<TDto>(IList<TDto> items, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : IHealthWritable
    {
        if (!IsSupported)
        {
            return new WriteHealthDataResult { Error = WriteHealthDataError.NotSupported };
        }

        try
        {
            _logger.LogInformation("iOS WriteHealthDataAsync<{DtoName}> ({Count} records)", typeof(TDto).Name, items.Count);

            var healthDataType = MetricDtoExtensions.GetWriteHealthDataType<TDto>();
            if (!HasHealthKitType(healthDataType))
            {
                return new WriteHealthDataResult { Error = WriteHealthDataError.DataTypeNotSupported };
            }

            if (shouldCheckPermissions)
            {
                var requiredPermission = MetricDtoExtensions.GetRequiredWritePermission<TDto>();
                var permissionResult = await RequestPermissions([requiredPermission], cancellationToken: cancellationToken);
                if (!permissionResult.IsSuccess)
                {
                    _logger.LogWarning("iOS Write: Permission denied for {DtoName}", typeof(TDto).Name);
                    return new WriteHealthDataResult
                    {
                        Error = PermissionRequestErrors.ToWriteError(permissionResult.Error),
                        ErrorException = permissionResult.ErrorException,
                    };
                }
            }

            using var healthStore = new HKHealthStore();
            var samples = new List<HKObject>();
            var plainSamples = new List<HKObject>();
            var savedAlone = new List<HKObject>();
            var isEverySampleSaved = false;

            try
            {
                foreach (var item in items)
                {
                    var seriesValues = item.ToHKSeriesValues();
                    if (seriesValues.Any())
                    {
                        var quantityType = HKQuantityType.Create(healthDataType.ToHKQuantityTypeIdentifier())!;
                        var series = await healthStore.SaveSeries(quantityType, seriesValues, HKQuantitySampleExtensions.CreateSyncMetadata(), cancellationToken);
                        if (series is null)
                        {
                            _logger.LogWarning("iOS Write: Failed to save a series of {Count} {DtoName} values", seriesValues.Count, typeof(TDto).Name);
                            return new WriteHealthDataResult { Error = WriteHealthDataError.PlatformWriteFailed };
                        }

                        savedAlone.Add(series);
                        samples.Add(series);
                        continue;
                    }

                    var sleepSession = item as SleepSessionWriteData;
                    if (sleepSession is not null)
                    {
                        var sleepSamples = sleepSession.ToHKCategorySamples();
                        plainSamples.AddRange(sleepSamples);
                        samples.Add(sleepSamples[0]);
                        continue;
                    }

                    var workoutEffort = item as WorkoutEffortWriteData;
                    if (workoutEffort is not null && OperatingSystem.IsIOSVersionAtLeast(18))
                    {
                        var score = await healthStore.SaveWorkoutEffort(workoutEffort, HKQuantitySampleExtensions.CreateSyncMetadata(), cancellationToken);
                        if (score is null)
                        {
                            _logger.LogWarning("iOS Write: Failed to save the effort of workout {WorkoutId}", workoutEffort.WorkoutId);
                            return new WriteHealthDataResult { Error = WriteHealthDataError.PlatformWriteFailed };
                        }

                        savedAlone.Add(score);
                        samples.Add(score);
                        continue;
                    }

                    var sample = item.ToHKObject();
                    if (sample is null)
                    {
                        _logger.LogWarning("iOS Write: Failed to convert {DtoName} to HKObject", typeof(TDto).Name);
                        return new WriteHealthDataResult { Error = WriteHealthDataError.DtoConversionFailed };
                    }

                    plainSamples.Add(sample);
                    samples.Add(sample);
                }

                var isNothingLeftToSave = savedAlone.Any() && !plainSamples.Any();
                isEverySampleSaved = isNothingLeftToSave || await healthStore.SaveAll([.. plainSamples], cancellationToken);
                if (!isEverySampleSaved)
                {
                    _logger.LogWarning("iOS Write: Failed to save {Count} {DtoName} records", samples.Count, typeof(TDto).Name);
                    return new WriteHealthDataResult { Error = WriteHealthDataError.PlatformWriteFailed };
                }
            }
            finally
            {
                // HealthKit saves each series and each effort score on its own, so a write that fails later has to take
                // the saved ones back.
                if (!isEverySampleSaved)
                {
                    foreach (var savedSample in savedAlone)
                    {
                        await healthStore.Delete(savedSample, CancellationToken.None);
                    }
                }
            }

            // HealthKit assigns a plain sample its UUID at construction (before SaveAll) and a series
            // when it is saved, so capturing them here carries no extra native round-trip. The ordering
            // of `samples` mirrors the input `items` list, so RecordIds[i] corresponds to items[i].
            var recordIds = samples.Select(x => x.Uuid.ToString()).ToList();

            _logger.LogInformation("iOS Write: Successfully wrote {Count} {DtoName} records", samples.Count, typeof(TDto).Name);
            return new WriteHealthDataResult { RecordIds = recordIds };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "iOS Write Exception for {DtoName}", typeof(TDto).Name);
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

    private async Task<UpdateHealthDataResult> UpdateHealthDataInternal<TDto>(string recordId, TDto item, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : IHealthWritable
    {
        if (!IsSupported)
        {
            return new UpdateHealthDataResult { Error = UpdateHealthDataError.NotSupported };
        }

        try
        {
            _logger.LogInformation("iOS UpdateHealthData<{DtoName}> ({RecordId})", typeof(TDto).Name, recordId);

            var healthDataType = MetricDtoExtensions.GetWriteHealthDataType<TDto>();
            if (!HasHealthKitType(healthDataType))
            {
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.DataTypeNotSupported };
            }

            if (shouldCheckPermissions)
            {
                var requiredPermission = MetricDtoExtensions.GetRequiredWritePermission<TDto>();
                var permissionResult = await RequestPermissions([requiredPermission], cancellationToken: cancellationToken);
                if (!permissionResult.IsSuccess)
                {
                    _logger.LogWarning("iOS Update: Permission denied for {DtoName}", typeof(TDto).Name);
                    return new UpdateHealthDataResult
                    {
                        Error = PermissionRequestErrors.ToUpdateError(permissionResult.Error),
                        ErrorException = permissionResult.ErrorException,
                    };
                }
            }

            if (!Guid.TryParse(recordId, out _))
            {
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.InvalidRecordId };
            }

            using var healthStore = new HKHealthStore();

            var existing = await healthStore.FindSampleById(healthDataType.ToHKSampleType(), recordId, cancellationToken);
            if (existing is null)
            {
                _logger.LogWarning("iOS Update: Record {RecordId} not found for {DtoName}", recordId, typeof(TDto).Name);
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.RecordNotFound };
            }

            // Sync-identifier replacement is source-scoped: HealthKit only replaces a sample when the
            // new save comes from the same source bundle that originally wrote it. A missing
            // SourceRevision is treated as cross-source for safety — we can't prove ownership.
            var ownBundle = NSBundle.MainBundle?.BundleIdentifier;
            var existingBundle = existing.SourceRevision?.Source?.BundleIdentifier;
            if (ownBundle is null || existingBundle != ownBundle)
            {
                _logger.LogWarning(
                    "iOS Update: Record {RecordId} authored by '{ExistingBundle}' but this app is '{OwnBundle}' — cross-source update not supported",
                    recordId, existingBundle, ownBundle);
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.CrossSourceNotSupported };
            }

            var sleepSession = item as SleepSessionWriteData;
            if (sleepSession is not null)
            {
                return await UpdateSleepSession(healthStore, recordId, sleepSession, cancellationToken);
            }

            var workoutEffort = item as WorkoutEffortWriteData;
            if (workoutEffort is not null && OperatingSystem.IsIOSVersionAtLeast(18))
            {
                return await UpdateWorkoutEffort(healthStore, existing, workoutEffort, cancellationToken);
            }

            // The sync identifier + version pair is what HealthKit keys atomic replacement off of.
            // Records written by older SDK versions (before stamping was introduced) or by third-party
            // apps that don't stamp will be missing one or both — they can't be updated in place and
            // callers should fall back to DeleteHealthData + WriteHealthData.
            var syncId = existing.Metadata?.SyncIdentifier;
            var syncVersion = existing.Metadata?.SyncVersion;
            if (syncId is null || syncVersion is null)
            {
                _logger.LogWarning("iOS Update: Record {RecordId} has no sync identifier/version — legacy record, not updatable in place", recordId);
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.LegacyRecordNotUpdatable };
            }

            HKObject? newSample;
            bool saved;

            var seriesValues = item.ToHKSeriesValues();
            if (seriesValues.Any())
            {
                var quantityType = HKQuantityType.Create(healthDataType.ToHKQuantityTypeIdentifier())!;
                var metadata = HKQuantitySampleExtensions.CreateSyncMetadata(syncId, syncVersion.Value + 1);
                newSample = await healthStore.SaveSeries(quantityType, seriesValues, metadata, cancellationToken);
                saved = newSample is not null;
            }
            else
            {
                newSample = item.ToHKObjectWithSyncMetadata(syncId, syncVersion.Value + 1);
                if (newSample is null)
                {
                    _logger.LogWarning("iOS Update: Failed to convert {DtoName} to HKObject", typeof(TDto).Name);
                    return new UpdateHealthDataResult { Error = UpdateHealthDataError.DtoConversionFailed };
                }

                // One atomic SaveAll: HealthKit recognises the reused sync identifier with the bumped
                // version and replaces the existing sample in place. No delete step, so no data-loss window.
                saved = await healthStore.SaveAll([newSample], cancellationToken);
            }

            if (newSample is null || !saved)
            {
                _logger.LogError("iOS Update: save failed for {DtoName} record {RecordId}", typeof(TDto).Name, recordId);
                return new UpdateHealthDataResult { Error = UpdateHealthDataError.UnexpectedException };
            }

            // HealthKit generates a fresh UUID for the replacement sample. The caller must re-link
            // their local record to this new ID — the old ID is no longer valid.
            var newRecordId = newSample.Uuid.ToString();
            _logger.LogInformation("iOS Update: Successfully updated {DtoName} (old={OldId}, new={NewId}, syncVersion={SyncVersion})",
                typeof(TDto).Name, recordId, newRecordId, syncVersion.Value + 1);
            return new UpdateHealthDataResult { RecordId = newRecordId };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "iOS Update error for {DtoName} record {RecordId}", typeof(TDto).Name, recordId);
            return new UpdateHealthDataResult
            {
                Error = UpdateHealthDataError.UnexpectedException,
                ErrorException = ex,
            };
        }
    }

    /// <summary>
    /// A session can have other parts after an update, so its samples can't replace each other one by one. The new ones
    /// are stored before the old ones go, so that a failure never loses the night.
    /// </summary>
    private async Task<UpdateHealthDataResult> UpdateSleepSession(HKHealthStore healthStore, string recordId, SleepSessionWriteData sleepSession, CancellationToken cancellationToken)
    {
        var oldSamples = await healthStore.FindSleepSamples(recordId, cancellationToken);
        if (!oldSamples.IsOwnSleepSession())
        {
            _logger.LogWarning("iOS Update: Sleep session {RecordId} was not written by this library, so its samples are only a guess and are not replaced", recordId);
            return new UpdateHealthDataResult { Error = UpdateHealthDataError.LegacyRecordNotUpdatable };
        }

        var newSamples = sleepSession.ToHKCategorySamples();
        var isSaved = await healthStore.SaveAll([.. newSamples], cancellationToken);
        if (!isSaved)
        {
            _logger.LogError("iOS Update: save failed for sleep session {RecordId}", recordId);
            return new UpdateHealthDataResult { Error = UpdateHealthDataError.UnexpectedException };
        }

        var isDeleted = await healthStore.DeleteAll([.. oldSamples], CancellationToken.None);
        if (!isDeleted)
        {
            _logger.LogError("iOS Update: the old samples of sleep session {RecordId} could not be deleted", recordId);
            await healthStore.DeleteAll([.. newSamples], CancellationToken.None);
            return new UpdateHealthDataResult { Error = UpdateHealthDataError.UnexpectedException };
        }

        return new UpdateHealthDataResult { RecordId = newSamples[0].Uuid.ToString() };
    }

    /// <summary>
    /// A new score already takes the place of the app's earlier one, but only for the same workout.
    /// </summary>
    [SupportedOSPlatform("ios18.0")]
    private static async Task<UpdateHealthDataResult> UpdateWorkoutEffort(HKHealthStore healthStore, HKSample existing, WorkoutEffortWriteData workoutEffort, CancellationToken cancellationToken)
    {
        var score = await healthStore.SaveWorkoutEffort(workoutEffort, HKQuantitySampleExtensions.CreateSyncMetadata(), cancellationToken);
        if (score is null)
        {
            return new UpdateHealthDataResult { Error = UpdateHealthDataError.UnexpectedException };
        }

        var remaining = await healthStore.FindSampleById(HealthDataType.WorkoutEffort.ToHKSampleType(), existing.Uuid.ToString(), cancellationToken);
        if (remaining is not null)
        {
            await healthStore.Delete(remaining, CancellationToken.None);
        }

        return new UpdateHealthDataResult { RecordId = score.Uuid.ToString() };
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
        if (!IsSupported)
        {
            return new HealthRecordReadResult<TDto>
            {
                Error = ReadHealthDataError.SdkUnavailable,
                ErrorException = new InvalidOperationException("HealthKit is not available on this device."),
            };
        }

        try
        {
            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!HasHealthKitType(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<HealthRecordReadResult<TDto>>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var permissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (!permissionResult.IsSuccess)
                {
                    return PermissionRequestErrors.ToReadResult<HealthRecordReadResult<TDto>>(permissionResult);
                }
            }

            if (healthDataType == HealthDataType.ActivityRings)
            {
                return await GetActivityRingsOfDay<TDto>(id, cancellationToken);
            }

            if (!Guid.TryParse(id, out var guid))
            {
                return new HealthRecordReadResult<TDto>
                {
                    ErrorException = new ArgumentException($"HealthKit record IDs must be a UUID; got '{id}'.", nameof(id)),
                };
            }

            if (healthDataType == HealthDataType.SleepSession)
            {
                using var sleepStore = new HKHealthStore();
                var sleepSession = await sleepStore.FindSleepSession(id, cancellationToken);
                return new HealthRecordReadResult<TDto> { Record = sleepSession as TDto };
            }

            var uuid = new NSUuid(guid.ToString());
            var predicate = HKQuery.GetPredicateForObject(uuid);

            var tcs = new TaskCompletionSource<(HKSample[]? Samples, NSError? Error)>();

            var query = new HKSampleQuery(
                healthDataType.ToHKSampleType(),
                predicate,
                1,
                null,
                (_, results, error) => tcs.TrySetResult((results, error))
            );

            using var store = new HKHealthStore();
            using var ct = cancellationToken.Register(() =>
            {
                tcs.TrySetCanceled();
                store.StopQuery(query);
            });

            store.ExecuteQuery(query);
            var (samples, queryError) = await tcs.Task;
            if (queryError is not null)
            {
                return new HealthRecordReadResult<TDto>
                {
                    ErrorException = new InvalidOperationException(
                        $"HealthKit sample query failed: {queryError.LocalizedDescription}"),
                };
            }

            if (samples is null)
            {
                return new HealthRecordReadResult<TDto>
                {
                    ErrorException = new InvalidOperationException(
                        "HealthKit sample query returned null results."),
                };
            }

            var sample = samples.FirstOrDefault();
            if (sample is null)
            {
                // Null sample = platform confirmed no such record; success with Record=null.
                return new HealthRecordReadResult<TDto>();
            }

            return new HealthRecordReadResult<TDto> { Record = await sample.ToDto<TDto>(store, cancellationToken) };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching health record {Id} for {DtoName}", id, typeof(TDto).Name);
            return new HealthRecordReadResult<TDto> { ErrorException = ex };
        }
    }

    private static async Task<HealthRecordReadResult<TDto>> GetActivityRingsOfDay<TDto>(string id, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        var day = ActivityRingDays.FromId(id);
        if (day is null)
        {
            return new HealthRecordReadResult<TDto>
            {
                ErrorException = new ArgumentException($"The id of activity rings is a day such as 2026-12-30; got '{id}'.", nameof(id)),
            };
        }

        using var store = new HKHealthStore();
        var activityRings = await store.ReadActivityRings(day.Value, day.Value, cancellationToken);
        return new HealthRecordReadResult<TDto> { Record = activityRings.FirstOrDefault() as TDto };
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
        if (!IsSupported)
        {
            return false;
        }

        try
        {
            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (healthDataType.ToHKSampleTypeOrNull() is null)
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
                var permissionResult = await RequestPermissions([readPermission, writePermission], cancellationToken: cancellationToken);
                if (!permissionResult.IsSuccess)
                {
                    return false;
                }
            }

            using var store = new HKHealthStore();
            var sample = await store.FindSampleById(healthDataType.ToHKSampleType(), id, cancellationToken);
            if (sample is null)
            {
                _logger.LogWarning("iOS Delete: Record {Id} not found for {DtoName}", id, typeof(TDto).Name);
                return false;
            }

            var isDeleted = healthDataType == HealthDataType.SleepSession
                ? await store.DeleteSleepSession(id, cancellationToken)
                : await store.Delete(sample, cancellationToken);

            if (isDeleted)
            {
                _logger.LogInformation("iOS Delete: Successfully deleted {DtoName} record {Id}", typeof(TDto).Name, id);
            }

            return isDeleted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "iOS Delete error for {DtoName} record {Id}", typeof(TDto).Name, id);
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
        if (!IsSupported)
        {
            return new AggregatedReadResult
            {
                Error = ReadHealthDataError.SdkUnavailable,
                ErrorException = new InvalidOperationException("HealthKit is not available on this device."),
            };
        }

        try
        {
            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!HasHealthKitType(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<AggregatedReadResult>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var permissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (!permissionResult.IsSuccess)
                {
                    return PermissionRequestErrors.ToReadResult<AggregatedReadResult>(permissionResult);
                }
            }

            var predicate = HKQuery.GetPredicateForSamples(
                timeRange.StartTime.ToNSDate(),
                timeRange.EndTime.ToNSDate(),
                HKQueryOptions.StrictStartDate
            );

            var statisticsInfo = GetStatisticsInfo(healthDataType);
            if (statisticsInfo is null)
            {
                _logger.LogWarning("Aggregation not supported for {DtoName}", typeof(TDto).Name);
                return new AggregatedReadResult { ErrorException = CreateAggregationNotSupported<TDto>() };
            }

            var (statisticsOption, healthKitUnit, unit) = statisticsInfo.Value;
            var quantityType = HKQuantityType.Create(healthDataType.ToHKQuantityTypeIdentifier())!;

            var tcs = new TaskCompletionSource<AggregatedReadResult>();

            var query = new HKStatisticsQuery(
                quantityType,
                predicate,
                statisticsOption,
                (_, statistics, error) =>
                {
                    if (error is not null && IsNoDataError(error))
                    {
                        tcs.TrySetResult(new AggregatedReadResult { Aggregate = null });
                        return;
                    }

                    if (error is not null)
                    {
                        tcs.TrySetResult(new AggregatedReadResult
                        {
                            ErrorException = new InvalidOperationException(
                                $"HealthKit statistics query failed: {error.LocalizedDescription}"),
                        });
                        return;
                    }

                    if (statistics is null)
                    {
                        tcs.TrySetResult(new AggregatedReadResult
                        {
                            ErrorException = new InvalidOperationException(
                                "HealthKit statistics query returned null statistics."),
                        });
                        return;
                    }

                    var quantity = IsCumulativeType(healthDataType)
                        ? statistics.SumQuantity()
                        : statistics.AverageQuantity();

                    if (quantity is null)
                    {
                        // No data in the window — legitimate empty, not an error.
                        tcs.TrySetResult(new AggregatedReadResult { Aggregate = null });
                        return;
                    }

                    var value = GetAggregateValue(quantity, healthKitUnit, unit);
                    var dataOrigins = ExtractDataOrigins(statistics);

                    tcs.TrySetResult(new AggregatedReadResult
                    {
                        Aggregate = new AggregatedResult
                        {
                            StartTime = timeRange.StartTime,
                            EndTime = timeRange.EndTime,
                            Value = value,
                            Unit = unit,
                            DataType = healthDataType,
                            DataSdk = HealthDataSdk.AppleHealthKit,
                            DataOrigins = dataOrigins,
                        },
                    });
                }
            );

            using var store = new HKHealthStore();
            using var ct = cancellationToken.Register(() =>
            {
                tcs.TrySetCanceled();
                store.StopQuery(query);
            });

            store.ExecuteQuery(query);
            var result = await tcs.Task;

            if (result.IsSuccess && result.Aggregate is not null)
            {
                _logger.LogInformation("iOS Aggregated {DtoName}: {Value}", typeof(TDto).Name, result.Aggregate.Value);
            }

            return result;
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

    private Task<AggregatedIntervalReadResult> GetAggregatedHealthDataByIntervalInternal<TDto>(HealthTimeRange timeRange, TimeSpan interval, TimeZoneInfo timeZone, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        if (interval <= TimeSpan.Zero)
        {
            return Task.FromResult(new AggregatedIntervalReadResult
            {
                ErrorException = new ArgumentOutOfRangeException(nameof(interval), interval, "Interval must be greater than zero."),
            });
        }

        var intervalComponents = new NSDateComponents
        {
            Day = (nint)interval.Days,
            Hour = (nint)interval.Hours,
            Minute = (nint)interval.Minutes,
            Second = (nint)interval.Seconds,
            Nanosecond = (nint)UnitsNet.Duration.FromMilliseconds(interval.Milliseconds).Nanoseconds,
        };

        return RunStatisticsCollectionQuery<TDto>(timeRange, intervalComponents, timeZone, shouldCheckPermissions, cancellationToken);
    }

    public partial Task<AggregatedIntervalReadResult> GetAggregatedHealthDataByCalendarPeriod<TDto>(HealthTimeRange timeRange, CalendarUnit unit, int count, TimeZoneInfo timeZone, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        if (count <= 0)
        {
            return Task.FromResult(new AggregatedIntervalReadResult
            {
                ErrorException = new ArgumentOutOfRangeException(nameof(count), count, "Count must be greater than zero."),
            });
        }

        // NSDateComponents are calendar-aware on the system calendar: setting Day/Month/Year
        // makes HKStatisticsCollectionQuery walk that unit at variable wall-clock length
        // (DST 23h/25h day, 28-31-day month, 365/366-day year) — exactly the variance
        // TimeSpan can't carry. Week is 7×day on every calendar so we map it to Day rather
        // than the positional NSDateComponents.WeekOfMonth.
        var intervalComponents = unit switch
        {
            CalendarUnit.Day => new NSDateComponents { Day = (nint)count },
            CalendarUnit.Week => new NSDateComponents { Day = (nint)(count * 7) },
            CalendarUnit.Month => new NSDateComponents { Month = (nint)count },
            CalendarUnit.Year => new NSDateComponents { Year = (nint)count },
            _ => throw new NotImplementedException($"{nameof(GetAggregatedHealthDataByCalendarPeriod)} has no handler for {nameof(CalendarUnit)}.{unit}."),
        };

        return RunStatisticsCollectionQuery<TDto>(timeRange, intervalComponents, timeZone, shouldCheckPermissions, cancellationToken);
    }

    private async Task<AggregatedIntervalReadResult> RunStatisticsCollectionQuery<TDto>(HealthTimeRange timeRange, NSDateComponents intervalComponents, TimeZoneInfo timeZone, bool shouldCheckPermissions, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        if (!IsSupported)
        {
            return new AggregatedIntervalReadResult
            {
                Error = ReadHealthDataError.SdkUnavailable,
                ErrorException = new InvalidOperationException("HealthKit is not available on this device."),
            };
        }

        try
        {
            var healthDataType = MetricDtoExtensions.GetHealthDataType<TDto>();
            if (!HasHealthKitType(healthDataType))
            {
                return UnsupportedDataTypes.ToReadResult<AggregatedIntervalReadResult>(healthDataType);
            }

            if (shouldCheckPermissions)
            {
                var permission = MetricDtoExtensions.GetRequiredPermission<TDto>();
                var permissionResult = await RequestPermissions([permission], cancellationToken: cancellationToken);
                if (!permissionResult.IsSuccess)
                {
                    return PermissionRequestErrors.ToReadResult<AggregatedIntervalReadResult>(permissionResult);
                }
            }

            // Snap the start instant to the calendar-day boundary in `timeZone` so bucket
            // anchors fall on local midnight. Without this, HKStatisticsCollectionQuery would
            // anchor every bucket to the caller's StartTime time-of-day, drifting across days.
            var alignedStart = timeRange.StartTime.SnapToCalendarDayStart(timeZone);

            var predicate = HKQuery.GetPredicateForSamples(
                alignedStart.ToNSDate(),
                timeRange.EndTime.ToNSDate(),
                HKQueryOptions.StrictStartDate
            );

            var statisticsInfo = GetStatisticsInfo(healthDataType);
            if (statisticsInfo is null)
            {
                _logger.LogWarning("Aggregation not supported for {DtoName}", typeof(TDto).Name);
                return new AggregatedIntervalReadResult { ErrorException = CreateAggregationNotSupported<TDto>() };
            }

            var (statisticsOption, healthKitUnit, unit) = statisticsInfo.Value;
            var quantityType = HKQuantityType.Create(healthDataType.ToHKQuantityTypeIdentifier())!;
            var isCumulative = IsCumulativeType(healthDataType);

            var tcs = new TaskCompletionSource<AggregatedIntervalReadResult>();

            var query = new HKStatisticsCollectionQuery(
                quantityType,
                predicate,
                statisticsOption,
                alignedStart.ToNSDate(),
                intervalComponents);

            query.InitialResultsHandler = (_, results, error) =>
            {
                if (error is not null && IsNoDataError(error))
                {
                    tcs.TrySetResult(new AggregatedIntervalReadResult { Buckets = [] });
                    return;
                }

                if (error is not null || results is null)
                {
                    tcs.TrySetResult(new AggregatedIntervalReadResult
                    {
                        ErrorException = new InvalidOperationException(
                            error is not null
                                ? $"HealthKit statistics query failed: {error.LocalizedDescription}"
                                : "HealthKit statistics query returned null results."),
                    });
                    return;
                }

                var aggregatedResults = new List<AggregatedResult>();

                results.EnumerateStatistics(
                    alignedStart.ToNSDate(),
                    timeRange.EndTime.ToNSDate(),
                    (statistics, _) =>
                    {
                        var quantity = isCumulative
                            ? statistics.SumQuantity()
                            : statistics.AverageQuantity();

                        if (quantity is null)
                        {
                            return;
                        }

                        var value = GetAggregateValue(quantity, healthKitUnit, unit);
                        // RebaseToZone preserves the absolute instant and rebases the carried
                        // offset onto `timeZone`. Without it the iOS path returns bucket
                        // boundaries as UTC `+00:00` because NSDate carries no zone info, so a
                        // "May 6 CEST midnight" bucket would surface as `2026-05-05 22:00 +0000`
                        // — same instant, but inconsistent with the Android path that produces
                        // locally-offset DateTimeOffsets via aggregateGroupByPeriod.
                        var bucketStart = statistics.StartDate.ToDateTimeOffset().RebaseToZone(timeZone);
                        var bucketEnd = statistics.EndDate.ToDateTimeOffset().RebaseToZone(timeZone);
                        var dataOrigins = ExtractDataOrigins(statistics);

                        aggregatedResults.Add(new AggregatedResult
                        {
                            StartTime = bucketStart,
                            EndTime = bucketEnd,
                            Value = value,
                            Unit = unit,
                            DataType = healthDataType,
                            DataSdk = HealthDataSdk.AppleHealthKit,
                            DataOrigins = dataOrigins
                        });
                    });

                tcs.TrySetResult(new AggregatedIntervalReadResult { Buckets = aggregatedResults });
            };

            using var store = new HKHealthStore();
            using var ct = cancellationToken.Register(() =>
            {
                tcs.TrySetCanceled();
                store.StopQuery(query);
            });

            store.ExecuteQuery(query);
            var result = await tcs.Task;

            if (result.IsSuccess)
            {
                _logger.LogInformation("Found {Count} interval buckets for {DtoName}", result.Buckets.Count, typeof(TDto).Name);
            }
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error aggregating health data by interval for {DtoName}", typeof(TDto).Name);
            return new AggregatedIntervalReadResult { ErrorException = ex };
        }
    }

    /// <summary>
    /// iOS uses HKAnchoredObjectQuery with opaque HKQueryAnchor objects instead of string tokens.
    /// HKQueryAnchor internally contains a rowid (database row position) and a clientToken (integrity hash).
    /// The clientToken allows HealthKit to detect database restructuring and force a full re-sync if needed.
    /// Since HKQueryAnchor conforms to NSSecureCoding but exposes no public value property,
    /// we serialize it via NSKeyedArchiver to Base64 — the Apple-endorsed persistence mechanism
    /// (confirmed by WWDC 2020 "Synchronize health data with HealthKit" and community consensus).
    /// </summary>
    public async partial Task<ChangesTokenResult> GetChangesToken(IList<HealthDataType> dataTypes, CancellationToken cancellationToken)
    {
        if (!IsSupported)
        {
            return new ChangesTokenResult
            {
                ErrorException = new InvalidOperationException("HealthKit is not available on this device."),
            };
        }

        try
        {
            var dataTypeStrings = dataTypes.Select(dt => dt.ToString()).ToList();
            var anchors = new Dictionary<string, string>();

            using var store = new HKHealthStore();

            foreach (var healthDataType in dataTypes)
            {
                if (healthDataType == HealthDataType.ExerciseSession)
                {
                    continue;
                }

                var sampleType = healthDataType.ToHKSampleType();

                var result = await RunAnchoredQuery(store, sampleType, HKQueryAnchor.Create(0), cancellationToken);

                if (result.Anchor is not null)
                {
                    anchors[healthDataType.ToString()] = SerializeAnchor(result.Anchor);
                }
            }

            var tokenData = new { Anchors = anchors, DataTypes = dataTypeStrings };

            _logger.LogInformation("iOS GetChangesToken: anchors serialized for {Count} data types", dataTypes.Count);
            return new ChangesTokenResult { Token = JsonSerializer.Serialize(tokenData) };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating changes token");
            return new ChangesTokenResult { ErrorException = ex };
        }
    }

    public async partial Task<ChangesReadResult> GetChanges(string token, CancellationToken cancellationToken)
    {
        if (!IsSupported)
        {
            return new ChangesReadResult
            {
                ErrorException = new InvalidOperationException("HealthKit is not available on this device."),
            };
        }

        try
        {
            var tokenJson = JsonSerializer.Deserialize<JsonElement>(token);
            var anchors = new Dictionary<string, string>();
            if (tokenJson.TryGetProperty("Anchors", out var anchorsElement))
            {
                foreach (var property in anchorsElement.EnumerateObject())
                {
                    var value = property.Value.GetString();
                    if (value is not null)
                    {
                        anchors[property.Name] = value;
                    }
                }
            }

            var dataTypeStrings = tokenJson.GetProperty("DataTypes").EnumerateArray()
                .Select(dt => dt.GetString())
                .Where(dt => dt is not null)
                .ToList();

            var allChanges = new List<HealthChange>();
            var nextAnchors = new Dictionary<string, string>(anchors);

            using var store = new HKHealthStore();

            foreach (var dtString in dataTypeStrings)
            {
                if (!Enum.TryParse<HealthDataType>(dtString, out var healthDataType))
                {
                    continue;
                }

                if (healthDataType == HealthDataType.ExerciseSession)
                {
                    continue;
                }

                var sampleType = healthDataType.ToHKSampleType();

                var anchor = anchors.TryGetValue(dtString!, out var anchorBase64)
                    ? DeserializeAnchor(anchorBase64)
                    : HKQueryAnchor.Create(0);

                var result = await RunAnchoredQuery(store, sampleType, anchor, cancellationToken);

                if (result.Added is not null)
                {
                    foreach (var sample in result.Added)
                    {
                        allChanges.Add(new HealthChange
                        {
                            Type = HealthChangeType.Upsert,
                            RecordId = sample.Uuid.ToString(),
                            DataType = healthDataType
                        });
                    }
                }

                if (result.Deleted is not null)
                {
                    foreach (var deletedObj in result.Deleted)
                    {
                        allChanges.Add(new HealthChange
                        {
                            Type = HealthChangeType.Deletion,
                            RecordId = deletedObj.Uuid.ToString(),
                            DataType = healthDataType
                        });
                    }
                }

                if (result.Anchor is not null)
                {
                    nextAnchors[dtString!] = SerializeAnchor(result.Anchor);
                }
            }

            var nextTokenData = new { Anchors = nextAnchors, DataTypes = dataTypeStrings };

            _logger.LogInformation("iOS GetChanges: {Count} changes found", allChanges.Count);

            return new ChangesReadResult
            {
                Changes = new HealthChangesResult
                {
                    Changes = allChanges,
                    NextToken = JsonSerializer.Serialize(nextTokenData),
                    HasMore = false,
                },
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health changes");
            return new ChangesReadResult { ErrorException = ex };
        }
    }

    private async Task<(HKSample[]? Added, HKDeletedObject[]? Deleted, HKQueryAnchor? Anchor)> RunAnchoredQuery(
        HKHealthStore store,
        HKSampleType sampleType,
        HKQueryAnchor anchor,
        CancellationToken cancellationToken)
    {
        var tcs = new TaskCompletionSource<(HKSample[]?, HKDeletedObject[]?, HKQueryAnchor?)>();

        var query = new HKAnchoredObjectQuery(
            sampleType,
            null,
            anchor,
            0,
            (_, addedObjects, deletedObjects, newAnchor, error) =>
            {
                if (error is not null)
                {
                    tcs.TrySetResult((null, null, null));
                    return;
                }

                tcs.TrySetResult((addedObjects, deletedObjects, newAnchor));
            }
        );

        using var ct = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled();
            store.StopQuery(query);
        });

        store.ExecuteQuery(query);
        return await tcs.Task;
    }

    private static string SerializeAnchor(HKQueryAnchor anchor)
    {
        var data = NSKeyedArchiver.GetArchivedData(anchor, true, out _);
        return Convert.ToBase64String(data.ToArray());
    }

    private static HKQueryAnchor DeserializeAnchor(string base64)
    {
        var bytes = Convert.FromBase64String(base64);
        var data = NSData.FromArray(bytes);
        var anchor = NSKeyedUnarchiver.GetUnarchivedObject(new ObjCRuntime.Class(typeof(HKQueryAnchor)), data, out _) as HKQueryAnchor;
        return anchor ?? HKQueryAnchor.Create(0);
    }

    private static bool IsCumulativeType<TDto>() where TDto : HealthMetricBase
    {
        return typeof(TDto) == typeof(StepsDto) ||
               typeof(TDto) == typeof(ActiveCaloriesBurnedDto);
    }

    private static bool IsCumulativeType(HealthDataType healthDataType)
    {
        return healthDataType is HealthDataType.Steps
            or HealthDataType.ActiveCaloriesBurned
            or HealthDataType.Hydration;
    }

    /// <returns>
    /// How to aggregate the type, or null for one that has no aggregate here. HealthKit throws when a quantity is read
    /// in a unit that does not fit it, and does so in the query's callback, where the call that waits for the answer
    /// never sees it. So a type without a row must not reach a query.
    /// https://developer.apple.com/documentation/healthkit/hkquantity/doublevalue(for:)
    /// </returns>
    private static (HKStatisticsOptions Option, HKUnit HealthKitUnit, string? Unit)? GetStatisticsInfo(HealthDataType healthDataType)
    {
        return healthDataType switch
        {
            HealthDataType.Steps => (HKStatisticsOptions.CumulativeSum, HKUnit.Count, null),
            HealthDataType.ActiveCaloriesBurned => (HKStatisticsOptions.CumulativeSum, HKUnit.Kilocalorie, Units.Kilocalorie),
            HealthDataType.Hydration => (HKStatisticsOptions.CumulativeSum, HKUnit.Liter, Units.Liter),
            HealthDataType.Weight => (HKStatisticsOptions.DiscreteAverage, HKUnit.FromString("kg"), Units.Kilogram),
            HealthDataType.HeartRate => (HKStatisticsOptions.DiscreteAverage, HKUnit.FromString("count/min"), Units.BeatsPerMinute),
            HealthDataType.RestingHeartRate => (HKStatisticsOptions.DiscreteAverage, HKUnit.FromString("count/min"), Units.BeatsPerMinute),
            HealthDataType.HeartRateVariabilitySdnn => (HKStatisticsOptions.DiscreteAverage, HKUnit.FromString("ms"), Units.Millisecond),
            HealthDataType.Height => (HKStatisticsOptions.DiscreteAverage, HKUnit.FromString("cm"), Units.Centimeter),
            HealthDataType.BodyFat => (HKStatisticsOptions.DiscreteAverage, HKUnit.Percent, Units.Percent),
            HealthDataType.OxygenSaturation => (HKStatisticsOptions.DiscreteAverage, HKUnit.Percent, Units.Percent),
            HealthDataType.Vo2Max => (HKStatisticsOptions.DiscreteAverage, HKUnit.FromString(Units.HKVo2Max), Units.Vo2Max),
            _ => null
        };
    }

    private static double GetAggregateValue(HKQuantity quantity, HKUnit healthKitUnit, string? unit)
    {
        var value = quantity.GetDoubleValue(healthKitUnit);

        return unit == Units.Percent
            ? Ratio.FromDecimalFractions(value).Percent // HKUnit.Percent is 0-1
            : value;
    }

    private static NotSupportedException CreateAggregationNotSupported<TDto>()
    {
        return new NotSupportedException($"Aggregation is not supported for {typeof(TDto).Name}.");
    }

    /// <summary>
    /// Extract the stable bundle identifiers of the <see cref="HKSource"/>s that contributed to
    /// an aggregate. Sources without a bundle identifier (pathological) are skipped.
    /// </summary>
    private static List<string> ExtractDataOrigins(HKStatistics statistics)
    {
        var sources = statistics.Sources;
        if (sources is null || sources.Count() == 0)
        {
            return [];
        }

        var origins = new List<string>((int)sources.Count());
        foreach (var source in sources)
        {
            if (source is HKSource hkSource && hkSource.BundleIdentifier is { } bundleId)
            {
                origins.Add(bundleId);
            }
        }

        return origins;
    }

    public partial void OpenStorePageOfHealthProvider() { }

    /// <remarks>
    /// No URL opens the Health permissions of an app; the user manages them in Settings > Health > Data Access &amp; Devices.
    /// </remarks>
    public partial Result<OpenPermissionSettingsError> OpenPermissionSettings()
    {
        return new Result<OpenPermissionSettingsError> { Error = OpenPermissionSettingsError.NotSupported };
    }

    private async Task<HealthDataReadResult<TDto>> GetCumulativeHealthDataAsync<TDto>(
        HKQuantityType quantityType,
        NSPredicate predicate,
        HealthTimeRange timeRange,
        HealthDataType healthDataType,
        CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        var tcs = new TaskCompletionSource<HealthDataReadResult<TDto>>();

        var query = new HKStatisticsQuery(
            quantityType,
            predicate,
            HKStatisticsOptions.CumulativeSum,
            (statisticsQuery, statistics, error) =>
            {
                if (error is not null && IsNoDataError(error))
                {
                    tcs.TrySetResult(new HealthDataReadResult<TDto> { Records = [] });
                    return;
                }

                if (error != null)
                {
                    tcs.TrySetResult(new HealthDataReadResult<TDto>
                    {
                        ErrorException = new InvalidOperationException(
                            $"HealthKit cumulative statistics query failed: {error.LocalizedDescription}"),
                    });
                    return;
                }

                if (statistics is null)
                {
                    tcs.TrySetResult(new HealthDataReadResult<TDto>
                    {
                        ErrorException = new InvalidOperationException(
                            "HealthKit cumulative statistics query returned null statistics."),
                    });
                    return;
                }

                // No SumQuantity is a legitimate "no cumulative data in window" — success with
                // empty Records, not a failure.
                var sum = statistics.SumQuantity();
                if (sum is null)
                {
                    tcs.TrySetResult(new HealthDataReadResult<TDto> { Records = [] });
                    return;
                }

                TDto? dto = null;

                if (typeof(TDto) == typeof(StepsDto))
                {
                    dto = new StepsDto
                    {
                        Id = Guid.NewGuid().ToString(),
                        DataOrigin = null,
                        DataSdk = HealthDataSdk.AppleHealthKit,
                        Timestamp = timeRange.StartTime,
                        Count = (long)sum.GetDoubleValue(HKUnit.Count),
                        StartTime = timeRange.StartTime,
                        EndTime = timeRange.EndTime
                    } as TDto;
                }
                else if (typeof(TDto) == typeof(ActiveCaloriesBurnedDto))
                {
                    dto = new ActiveCaloriesBurnedDto
                    {
                        Id = Guid.NewGuid().ToString(),
                        DataOrigin = null,
                        DataSdk = HealthDataSdk.AppleHealthKit,
                        Timestamp = timeRange.StartTime,
                        Energy = sum.GetDoubleValue(HKUnit.Kilocalorie),
                        StartTime = timeRange.StartTime,
                        EndTime = timeRange.EndTime,
                        Unit = Units.Kilocalorie
                    } as TDto;
                }

                tcs.TrySetResult(new HealthDataReadResult<TDto>
                {
                    Records = dto is not null ? [dto] : [],
                });
            }
        );

        using var store = new HKHealthStore();
        using var ct = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled();
            store.StopQuery(query);
        });

        store.ExecuteQuery(query);
        var result = await tcs.Task;

        if (result.IsSuccess && result.Records.Count > 0)
        {
            _logger.LogInformation("Found cumulative {DtoName}: {Value}", typeof(TDto).Name,
                result.Records[0] is StepsDto steps ? steps.Count.ToString() :
                result.Records[0] is ActiveCaloriesBurnedDto cal ? cal.Energy.ToString("F0") : "N/A");
        }

        return result;
    }

    public partial Task<DateTime> GetEarliestAccessibleDateTime(CancellationToken cancellationToken)
    {
        // HealthKit has no documented lookback cap and authorization grants retroactive read
        // access for the entire on-device history. We return the HealthTimeRange floor
        // (Unix epoch) instead of DateTime.MinValue so callers can feed this value straight
        // back into HealthTimeRange / aggregation queries without tripping the sentinel-value
        // blowup described on HealthTimeRange.MinSupportedStartUtc.
        return Task.FromResult(HealthTimeRange.MinSupportedStartUtc.UtcDateTime);
    }
}