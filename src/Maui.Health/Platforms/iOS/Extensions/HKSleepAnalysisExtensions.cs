using Foundation;
using HealthKit;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.HealthKit;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;
using Microsoft.Maui.Platform;

namespace Maui.Health.Platforms.iOS.Extensions;

/// <summary>
/// Reads and writes sleep sessions, which HealthKit stores as samples that don't name their session.
/// See <see cref="SleepSessions"/> for how they are put together.
/// </summary>
internal static class HKSleepAnalysisExtensions
{
    /// <returns>The sessions that begin in the time range, newest first.</returns>
    internal static async Task<IReadOnlyList<SleepSessionDto>> ReadSleepSessions(this HKHealthStore healthStore, HealthTimeRange timeRange, CancellationToken cancellationToken)
    {
        var sessions = await healthStore.ReadSessionSamples(timeRange.StartTime, timeRange.EndTime, cancellationToken);

        return [.. sessions
            .Select(ToSleepSessionDto)
            .Where(x => x.StartTime >= timeRange.StartTime && x.StartTime < timeRange.EndTime)
            .OrderByDescending(x => x.StartTime)];
    }

    /// <param name="healthStore">The store to read from</param>
    /// <param name="id">The id of any sample of the session</param>
    /// <param name="cancellationToken">Cancellation token</param>
    internal static async Task<SleepSessionDto?> FindSleepSession(this HKHealthStore healthStore, string id, CancellationToken cancellationToken)
    {
        var samples = await healthStore.FindSleepSamples(id, cancellationToken);

        return samples.Any()
            ? ToSleepSessionDto(samples)
            : null;
    }

    /// <param name="healthStore">The store to read from</param>
    /// <param name="id">The id of any sample of the session</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Every sample of the session, or none when there is no such sample.</returns>
    internal static async Task<IReadOnlyList<HKCategorySample>> FindSleepSamples(this HKHealthStore healthStore, string id, CancellationToken cancellationToken)
    {
        var sample = await healthStore.FindSampleById(HealthDataType.SleepSession.ToHKSampleType(), id, cancellationToken);
        if (sample is null)
        {
            return [];
        }

        var sessions = await healthStore.ReadSessionSamples(sample.StartDate.ToDateTimeOffset(), sample.EndDate.ToDateTimeOffset(), cancellationToken);

        return sessions.FirstOrDefault(x => x.Any(y => y.Uuid.IsEqual(sample.Uuid))) ?? [];
    }

    /// <param name="healthStore">The store to delete from</param>
    /// <param name="id">The id of any sample of the session</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True when every sample of the session is deleted, false when none is.</returns>
    internal static async Task<bool> DeleteSleepSession(this HKHealthStore healthStore, string id, CancellationToken cancellationToken)
    {
        var samples = await healthStore.FindSleepSamples(id, cancellationToken);
        if (!samples.Any())
        {
            return false;
        }

        return await healthStore.DeleteAll([.. samples], cancellationToken);
    }

    /// <returns>Whether this library wrote the samples, and so knows for certain that they are one session.</returns>
    internal static bool IsOwnSleepSession(this IReadOnlyList<HKCategorySample> samples)
    {
        return samples.Any() && samples.All(x => x.GetSessionId() is not null);
    }

    /// <returns>The samples to store for the session. The first one gives the session its id.</returns>
    internal static IReadOnlyList<HKObject> ToHKCategorySamples(this SleepSessionWriteData dto)
    {
        var sessionId = Guid.NewGuid().ToString();

        return [.. SleepSessions.ToParts(dto).Select(x => HKCategorySample.FromType(
            HKCategoryType.Create(HKCategoryTypeIdentifier.SleepAnalysis)!,
            (nint)(long)ToHKSleepAnalysis(x.Type),
            x.StartTime.ToNSDate(),
            x.EndTime.ToNSDate(),
            CreateMetadata(sessionId)))];
    }

    private static async Task<IReadOnlyList<IReadOnlyList<HKCategorySample>>> ReadSessionSamples(
        this HKHealthStore healthStore,
        DateTimeOffset startTime,
        DateTimeOffset endTime,
        CancellationToken cancellationToken)
    {
        var predicate = HKQuery.GetPredicateForSamples(
            (startTime - SleepSessions.LongestSession).ToNSDate(),
            (endTime + SleepSessions.LongestSession).ToNSDate(),
            HKQueryOptions.None);

        var samples = await healthStore.ReadSamples(HealthDataType.SleepSession.ToHKSampleType(), predicate, cancellationToken);
        var samplesById = samples.OfType<HKCategorySample>().ToDictionary(x => x.Uuid.ToString());

        return [.. SleepSessions
            .Group(samplesById.Values.Select(ToSleepSample))
            .Select(session => session.Select(x => samplesById[x.Id]).ToList())];
    }

    /// <param name="samples">The samples of one session, in the order that <see cref="SleepSessions.Group"/> gave them</param>
    private static SleepSessionDto ToSleepSessionDto(IReadOnlyList<HKCategorySample> samples)
    {
        var sleepSamples = samples.Select(ToSleepSample).ToList();
        var firstSample = samples[0];
        var startTime = sleepSamples[0].StartTime;

        return new SleepSessionDto
        {
            Id = sleepSamples[0].Id,
            DataOrigin = sleepSamples[0].Source,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = HKQuantitySampleExtensions.CreateDeviceDetail(firstSample.Device),
            Timestamp = startTime,
            StartTime = startTime,
            EndTime = sleepSamples.MaxBy(x => x.EndTime)!.EndTime,
            Stages = SleepSessions.ToStages(sleepSamples)
        };
    }

    private static SleepSample ToSleepSample(HKCategorySample sample)
    {
        return new SleepSample
        {
            Id = sample.Uuid.ToString(),
            Source = sample.SourceRevision?.Source?.BundleIdentifier,
            SessionId = sample.GetSessionId(),
            StartTime = sample.ToRecordingDateTimeOffset(sample.StartDate),
            EndTime = sample.ToRecordingDateTimeOffset(sample.EndDate),
            Type = ToSleepStageType(sample.Value)
        };
    }

    private static string? GetSessionId(this HKCategorySample sample)
    {
        return sample.WeakMetadata?.ObjectForKey(new NSString(SleepSessions.SessionIdKey))?.ToString();
    }

    /// <summary>
    /// Apple recommends the time zone for sleep. Without it, a night reads with the times of UTC.
    /// https://developer.apple.com/documentation/healthkit/hkcategorytypeidentifier/sleepanalysis
    /// </summary>
    private static NSMutableDictionary<NSString, NSObject> CreateMetadata(string sessionId)
    {
        var metadata = HKQuantitySampleExtensions.CreateSyncMetadata();
        metadata[new NSString(SleepSessions.SessionIdKey)] = new NSString(sessionId);
        metadata[HKMetadataKey.TimeZone] = new NSString(NSTimeZone.LocalTimeZone.Name);

        return metadata;
    }

    private static SleepStageType ToSleepStageType(nint sleepAnalysis)
    {
        return (HKCategoryValueSleepAnalysis)(long)sleepAnalysis switch
        {
            HKCategoryValueSleepAnalysis.Asleep => SleepStageType.Sleeping,
            HKCategoryValueSleepAnalysis.Awake => SleepStageType.Awake,
#pragma warning disable CA1416 // Older systems have no samples with these values
            HKCategoryValueSleepAnalysis.AsleepCore => SleepStageType.Light,
            HKCategoryValueSleepAnalysis.AsleepDeep => SleepStageType.Deep,
            HKCategoryValueSleepAnalysis.AsleepREM => SleepStageType.Rem,
#pragma warning restore CA1416
            _ => SleepStageType.Unknown
        };
    }

    private static HKCategoryValueSleepAnalysis ToHKSleepAnalysis(SleepStageType type)
    {
        if (type == SleepStageType.Unknown)
        {
            return HKCategoryValueSleepAnalysis.InBed;
        }

        if (type == SleepStageType.Awake)
        {
            return HKCategoryValueSleepAnalysis.Awake;
        }

        if (!OperatingSystem.IsIOSVersionAtLeast(16))
        {
            return HKCategoryValueSleepAnalysis.Asleep;
        }

        return type switch
        {
            SleepStageType.Light => HKCategoryValueSleepAnalysis.AsleepCore,
            SleepStageType.Deep => HKCategoryValueSleepAnalysis.AsleepDeep,
            SleepStageType.Rem => HKCategoryValueSleepAnalysis.AsleepREM,
            _ => HKCategoryValueSleepAnalysis.Asleep
        };
    }
}
