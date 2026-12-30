using Foundation;
using HealthKit;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models.Metrics;
using Maui.Health.Platforms.iOS.Helpers;

namespace Maui.Health.Platforms.iOS.Extensions;

/// <summary>
/// Reads the activity rings, which are no samples: they have a query of their own, and only the system writes them.
/// </summary>
internal static class HKActivitySummaryExtensions
{
    private const int _commonEra = 1;

    /// <returns>The rings of the days from the first to the last, newest first.</returns>
    /// <exception cref="InvalidOperationException">HealthKit could not run the query.</exception>
    internal static async Task<IReadOnlyList<ActivityRingsDto>> ReadActivityRings(this HKHealthStore healthStore, DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken)
    {
        using var calendar = new NSCalendar(NSCalendarType.Gregorian);
        var predicate = HKQuery.GetPredicateForActivitySummariesBetween(firstDay.ToDateComponents(calendar), lastDay.ToDateComponents(calendar));

        var tcs = new TaskCompletionSource<HKActivitySummary[]>();
        var query = new HKActivitySummaryQuery(predicate, (_, summaries, error) =>
        {
            if (error is not null)
            {
                tcs.TrySetException(new InvalidOperationException(
                    $"HealthKit activity summary query failed: {error.LocalizedDescription}"));
                return;
            }

            tcs.TrySetResult(summaries ?? []);
        });

        using var ct = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled();
            healthStore.StopQuery(query);
        });

        healthStore.ExecuteQuery(query);
        var activitySummaries = await tcs.Task;

        return [.. activitySummaries.Select(x => x.ToActivityRingsDto(calendar)).OrderByDescending(x => x.Day)];
    }

    /// <summary>
    /// HealthKit throws for components without a calendar.
    /// </summary>
    private static NSDateComponents ToDateComponents(this DateOnly day, NSCalendar calendar)
    {
        return new NSDateComponents
        {
            Calendar = calendar,
            Era = _commonEra,
            Year = day.Year,
            Month = day.Month,
            Day = day.Day
        };
    }

    private static ActivityRingsDto ToActivityRingsDto(this HKActivitySummary summary, NSCalendar calendar)
    {
        var components = summary.DateComponentsForCalendar(calendar);
        var day = new DateOnly((int)components.Year, (int)components.Month, (int)components.Day);
        var isMoveTime = summary.ActivityMoveMode == HKActivityMoveMode.AppleMoveTime;

        // Before iOS 16, a user could not be without these two goals
        var exerciseGoal = OperatingSystem.IsIOSVersionAtLeast(16)
            ? summary.ExerciseTimeGoal
            : summary.AppleExerciseTimeGoal;
        var standGoal = OperatingSystem.IsIOSVersionAtLeast(16)
            ? summary.StandHoursGoal
            : summary.AppleStandHoursGoal;

        return new ActivityRingsDto
        {
            Id = ActivityRingDays.ToId(day),
            DataSdk = HealthDataSdk.AppleHealthKit,
            Timestamp = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local)),
            Day = day,
            EnergyBurned = isMoveTime ? null : summary.ActiveEnergyBurned.GetDoubleValue(HKUnit.Kilocalorie),
            EnergyBurnedGoal = isMoveTime ? null : summary.ActiveEnergyBurnedGoal.GetDoubleValue(HKUnit.Kilocalorie),
            MoveMinutes = isMoveTime ? summary.AppleMoveTime.GetDoubleValue(HKUnit.Minute) : null,
            MoveMinutesGoal = isMoveTime ? summary.AppleMoveTimeGoal.GetDoubleValue(HKUnit.Minute) : null,
            ExerciseMinutes = summary.AppleExerciseTime.GetDoubleValue(HKUnit.Minute),
            ExerciseMinutesGoal = exerciseGoal?.GetDoubleValue(HKUnit.Minute),
            StandHours = (int)summary.AppleStandHours.GetDoubleValue(HKUnit.Count),
            StandHoursGoal = (int?)standGoal?.GetDoubleValue(HKUnit.Count),
            IsPaused = OperatingSystem.IsIOSVersionAtLeast(18) && summary.Paused
        };
    }
}
