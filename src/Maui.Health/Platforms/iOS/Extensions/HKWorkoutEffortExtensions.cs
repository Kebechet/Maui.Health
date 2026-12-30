using System.Runtime.Versioning;
using Foundation;
using HealthKit;
using Kebechet.Types.Health.Models.Metrics.Write;

namespace Maui.Health.Platforms.iOS.Extensions;

/// <summary>
/// HealthKit stores the effort of a workout as a sample of its own and keeps which workout it belongs to.
/// </summary>
[SupportedOSPlatform("ios18.0")]
internal static class HKWorkoutEffortExtensions
{
    private const int _lowestScore = 1;
    private const int _highestScore = 10;

    /// <returns>The stored score, or null when HealthKit refused it.</returns>
    /// <exception cref="ArgumentException">The score is out of range, or there is no such workout.</exception>
    internal static async Task<HKQuantitySample?> SaveWorkoutEffort(this HKHealthStore healthStore, WorkoutEffortWriteData workoutEffort, NSDictionary metadata, CancellationToken cancellationToken)
    {
        if (workoutEffort.Score is < _lowestScore or > _highestScore)
        {
            throw new ArgumentOutOfRangeException(nameof(workoutEffort), workoutEffort.Score, $"An effort score goes from {_lowestScore} to {_highestScore}.");
        }

        var workout = await healthStore.FindWorkoutById(workoutEffort.WorkoutId, cancellationToken);
        if (workout is null)
        {
            throw new ArgumentException($"HealthKit has no workout with the id '{workoutEffort.WorkoutId}'.", nameof(workoutEffort));
        }

        var earlierScores = await healthStore.ReadOwnWorkoutEfforts(workout, cancellationToken);
        var score = HKQuantitySample.FromType(
            HKQuantityType.Create(HKQuantityTypeIdentifier.WorkoutEffortScore)!,
            HKQuantity.FromQuantity(HKUnit.AppleEffortScoreUnit, workoutEffort.Score),
            workout.StartDate,
            workout.EndDate,
            metadata);

        var isSaved = await healthStore.SaveForWorkout(score, workout, cancellationToken);
        if (!isSaved)
        {
            return null;
        }

        if (earlierScores.Any())
        {
            await healthStore.DeleteAll([.. earlierScores], CancellationToken.None);
        }

        return score;
    }

    private static async Task<bool> SaveForWorkout(this HKHealthStore healthStore, HKQuantitySample score, HKWorkout workout, CancellationToken cancellationToken)
    {
        var tcs = new TaskCompletionSource<bool>();
        healthStore.RelateWorkoutEffortSample(score, workout, activity: null, (success, error) => tcs.TrySetResult(success && error is null));

        using var ct = cancellationToken.Register(() => tcs.TrySetCanceled());
        return await tcs.Task;
    }

    /// <summary>
    /// The scores of this app for the workout. None when they can't be read: an app that only asked for writing gets an
    /// error from HealthKit instead of its own scores.
    /// </summary>
    private static async Task<IReadOnlyList<HKSample>> ReadOwnWorkoutEfforts(this HKHealthStore healthStore, HKWorkout workout, CancellationToken cancellationToken)
    {
        var predicate = HKQuery.GetPredicateForWorkoutEffortSamplesRelatedToWorkout(workout, activity: null);
        var scoreType = HKQuantityType.Create(HKQuantityTypeIdentifier.WorkoutEffortScore)!;
        var ownBundle = NSBundle.MainBundle.BundleIdentifier;

        try
        {
            var scores = await healthStore.ReadSamples(scoreType, predicate, cancellationToken);
            return [.. scores.Where(x => x.SourceRevision?.Source?.BundleIdentifier == ownBundle)];
        }
        catch (InvalidOperationException)
        {
            return [];
        }
    }
}
