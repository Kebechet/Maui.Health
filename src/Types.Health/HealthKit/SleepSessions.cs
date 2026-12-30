using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;

namespace Kebechet.Types.Health.HealthKit;

/// <summary>
/// Turns HealthKit's sleep samples into sessions and back. HealthKit stores one sample for the time in bed and others,
/// which overlap it, for what happened in that time; nothing says which samples belong together. It is here so that a
/// night is the same in a phone app and in a watch app.
/// https://developer.apple.com/documentation/healthkit/hkcategoryvaluesleepanalysis
/// </summary>
public static class SleepSessions
{
    /// <summary>
    /// Metadata of every sample that Kebechet.Maui.Health writes for a session, so that two naps shortly after each other
    /// stay two sessions.
    /// </summary>
    public const string SessionIdKey = "KebechetHealthSleepSessionId";

    /// <summary>
    /// The longest time between two samples of the same session. Time awake in the night is often left out: an Apple
    /// Watch, for example, stores it only between two samples of sleep.
    /// </summary>
    public static readonly TimeSpan LongestGap = TimeSpan.FromHours(1);

    /// <summary>
    /// How far around a time to read samples, so that a session which only begins or ends there is found whole.
    /// </summary>
    public static readonly TimeSpan LongestSession = TimeSpan.FromDays(1);

    /// <summary>
    /// Puts the samples of each session together.
    /// </summary>
    /// <returns>
    /// The samples of each session, oldest first. The first one gives the session its id.
    /// </returns>
    public static IReadOnlyList<IReadOnlyList<SleepSample>> Group(IEnumerable<SleepSample> samples)
    {
        var sessions = new List<IReadOnlyList<SleepSample>>();

        foreach (var samplesOfSource in samples.GroupBy(x => (x.Source, x.SessionId)))
        {
            if (samplesOfSource.Key.SessionId is not null)
            {
                sessions.Add([.. InOrder(samplesOfSource)]);
                continue;
            }

            sessions.AddRange(SplitAtGaps(InOrder(samplesOfSource)));
        }

        return sessions;
    }

    /// <summary>
    /// The stages of one session. Where samples overlap, the more precise one counts: a known stage before sleep
    /// without a stage, and both before the time in bed.
    /// </summary>
    public static IReadOnlyList<SleepStage> ToStages(IReadOnlyList<SleepSample> session)
    {
        var stages = new List<SleepStage>();

        foreach (var samples in session.GroupBy(x => GetPrecision(x.Type)).OrderByDescending(x => x.Key))
        {
            foreach (var sample in InOrder(samples))
            {
                stages.AddRange(GetUncoveredParts(sample.StartTime, sample.EndTime, sample.Type, stages));
            }
        }

        return [.. stages.OrderBy(x => x.StartTime)];
    }

    /// <summary>
    /// Splits a session into what HealthKit stores.
    /// </summary>
    /// <returns>
    /// What to store for the session, oldest first: the time in bed as
    /// <see cref="SleepStageType.Unknown"/>, and every stage that HealthKit has.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The times are ones that Health Connect refuses. HealthKit would store them, and the session would read differently.
    /// </exception>
    public static IReadOnlyList<SleepStage> ToParts(SleepSessionWriteData session)
    {
        ThrowIfInvalid(session);

        var timeOutOfBed = session.Stages.Where(x => x.Type == SleepStageType.OutOfBed).ToList();
        var timeInBed = GetUncoveredParts(session.StartTime, session.EndTime, SleepStageType.Unknown, timeOutOfBed);

        var stages = session.Stages
            .Where(x => x.Type != SleepStageType.Unknown)
            .Select(x => new SleepStage { StartTime = x.StartTime, EndTime = x.EndTime, Type = ToStoredType(x.Type) });

        return [.. timeInBed.Concat(stages).OrderBy(x => x.StartTime).ThenBy(x => GetPrecision(x.Type))];
    }

    /// <summary>
    /// Oldest first, and the time in bed before a stage that begins with it, so that the first sample, which names the
    /// session, does not depend on the order in which HealthKit returns them.
    /// </summary>
    private static IOrderedEnumerable<SleepSample> InOrder(IEnumerable<SleepSample> samples)
    {
        return samples
            .OrderBy(x => x.StartTime)
            .ThenBy(x => GetPrecision(x.Type))
            .ThenBy(x => x.Id, StringComparer.Ordinal);
    }

    private static IEnumerable<IReadOnlyList<SleepSample>> SplitAtGaps(IEnumerable<SleepSample> samples)
    {
        var session = new List<SleepSample>();
        var endTime = DateTimeOffset.MinValue;

        foreach (var sample in samples)
        {
            if (session.Any() && sample.StartTime - endTime > LongestGap)
            {
                yield return session;
                session = [];
            }

            session.Add(sample);
            endTime = sample.EndTime > endTime
                ? sample.EndTime
                : endTime;
        }

        if (session.Any())
        {
            yield return session;
        }
    }

    /// <param name="startTime">Start of the time to cover</param>
    /// <param name="endTime">End of the time to cover</param>
    /// <param name="type">The type of the returned parts</param>
    /// <param name="stages">What covers a part of the time already. These don't overlap each other.</param>
    private static List<SleepStage> GetUncoveredParts(DateTimeOffset startTime, DateTimeOffset endTime, SleepStageType type, IEnumerable<SleepStage> stages)
    {
        var parts = new List<SleepStage>();
        var partStartTime = startTime;

        foreach (var stage in stages.Where(x => x.StartTime < endTime && x.EndTime > startTime).OrderBy(x => x.StartTime))
        {
            if (stage.StartTime > partStartTime)
            {
                parts.Add(new SleepStage { StartTime = partStartTime, EndTime = stage.StartTime, Type = type });
            }

            partStartTime = stage.EndTime;
        }

        if (partStartTime < endTime)
        {
            parts.Add(new SleepStage { StartTime = partStartTime, EndTime = endTime, Type = type });
        }

        return parts;
    }

    private static int GetPrecision(SleepStageType type)
    {
        return type switch
        {
            SleepStageType.Unknown => 0,
            SleepStageType.Sleeping => 1,
            _ => 2
        };
    }

    private static SleepStageType ToStoredType(SleepStageType type)
    {
        return type switch
        {
            SleepStageType.AwakeInBed => SleepStageType.Awake,
            SleepStageType.OutOfBed => SleepStageType.Awake,
            _ => type
        };
    }

    private static void ThrowIfInvalid(SleepSessionWriteData session)
    {
        if (session.StartTime >= session.EndTime)
        {
            throw new ArgumentException("A sleep session has to end after its start.", nameof(session));
        }

        var previousEndTime = session.StartTime;
        foreach (var stage in session.Stages.OrderBy(x => x.StartTime))
        {
            if (stage.StartTime >= stage.EndTime)
            {
                throw new ArgumentException($"The sleep stage at {stage.StartTime:O} has to end after its start.", nameof(session));
            }

            if (stage.StartTime < previousEndTime || stage.EndTime > session.EndTime)
            {
                throw new ArgumentException($"The sleep stage at {stage.StartTime:O} overlaps another one or lies outside of the session.", nameof(session));
            }

            previousEndTime = stage.EndTime;
        }
    }
}
