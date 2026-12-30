using Foundation;
using HealthKit;
using Kebechet.Types.Health.Models.Metrics;
using Maui.Health.Platforms.iOS.Helpers;

namespace Maui.Health.Platforms.iOS.Extensions;

/// <summary>
/// Extension methods for HKHealthStore to simplify common HealthKit operations.
/// </summary>
internal static class HKHealthStoreExtensions
{
    /// <summary>
    /// No limit on query results (returns all matching records).
    /// </summary>
    private const nuint NoLimit = 0;
    /// <summary>
    /// Saves an HKObject to HealthKit asynchronously.
    /// </summary>
    /// <param name="healthStore">The HKHealthStore instance</param>
    /// <param name="sample">The HKObject to save</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if saved successfully, false otherwise</returns>
    internal static Task<bool> Save(
        this HKHealthStore healthStore,
        HKObject sample,
        CancellationToken cancellationToken = default)
    {
        return healthStore.SaveAll([sample], cancellationToken);
    }

    /// <summary>
    /// Saves multiple HKObjects to HealthKit in a single call.
    /// </summary>
    internal static async Task<bool> SaveAll(
        this HKHealthStore healthStore,
        HKObject[] samples,
        CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource<bool>();

        healthStore.SaveObjects(samples, (success, error) =>
        {
            if (error is not null)
            {
                tcs.TrySetResult(false);
            }
            else
            {
                tcs.TrySetResult(success);
            }
        });

        using var ct = cancellationToken.Register(() => tcs.TrySetCanceled());
        return await tcs.Task;
    }

    /// <summary>
    /// Saves the values as one series sample. HealthKit builds such a sample, and saves it, only through a series
    /// builder, so it cannot go into a <see cref="SaveAll"/> with other samples.
    /// https://developer.apple.com/documentation/healthkit/hkquantityseriessamplebuilder
    /// </summary>
    /// <returns>The saved sample, or null when HealthKit refused it.</returns>
    internal static async Task<HKQuantitySample?> SaveSeries(
        this HKHealthStore healthStore,
        HKQuantityType quantityType,
        IReadOnlyList<HKQuantityValue> values,
        NSDictionary metadata,
        CancellationToken cancellationToken = default)
    {
        using var builder = new HKQuantitySeriesSampleBuilder(healthStore, quantityType, values[0].Date, device: null);

        foreach (var value in values)
        {
            var isInserted = builder.Insert(value.Quantity, value.Date, out _);
            if (!isInserted)
            {
                builder.Discard();
                return null;
            }
        }

        var tcs = new TaskCompletionSource<HKQuantitySample?>();
        builder.FinishSeries(metadata, endDate: null, (samples, _) => tcs.TrySetResult(samples?.FirstOrDefault()));

        using var ct = cancellationToken.Register(() => tcs.TrySetCanceled());
        return await tcs.Task;
    }

    /// <summary>
    /// Reads the values of a sample, oldest first. A sample with a <see cref="HKQuantitySample.Count"/> above 1 holds
    /// several, and its <see cref="HKQuantitySample.Quantity"/> is only their average or sum.
    /// https://developer.apple.com/documentation/healthkit/hkquantitysample/quantity
    /// </summary>
    internal static async Task<IReadOnlyList<HKQuantityValue>> ReadValues(
        this HKHealthStore healthStore,
        HKQuantitySample sample,
        CancellationToken cancellationToken = default)
    {
        if (sample.Count <= 1)
        {
            return [new HKQuantityValue(sample.StartDate, sample.Quantity)];
        }

        var values = new List<HKQuantityValue>();
        var tcs = new TaskCompletionSource();

        // The constructor that replaces this deprecated one cannot be called from .NET: its binding lacks the
        // quantitySample parameter of Apple's handler, so `done` and `error` would be read from the wrong arguments.
        // https://github.com/dotnet/macios/blob/main/src/healthkit.cs (HKQuantitySeriesSampleQueryQuantityHandler)
        // https://developer.apple.com/documentation/healthkit/hkquantityseriessamplequery/init(quantitytype:predicate:quantityhandler:)
#pragma warning disable CA1422
        var query = new HKQuantitySeriesSampleQuery(
            sample,
            (_, quantity, date, isDone, error) =>
            {
                if (error is not null)
                {
                    tcs.TrySetException(new InvalidOperationException(
                        $"HealthKit series query failed: {error.LocalizedDescription}"));
                    return;
                }

                if (quantity is not null && date is not null)
                {
                    values.Add(new HKQuantityValue(date, quantity));
                }

                if (isDone)
                {
                    tcs.TrySetResult();
                }
            });
#pragma warning restore CA1422

        using var ct = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled();
            healthStore.StopQuery(query);
        });

        healthStore.ExecuteQuery(query);
        await tcs.Task;

        return values;
    }

    /// <summary>
    /// Deletes an HKObject from HealthKit asynchronously.
    /// </summary>
    /// <remarks>
    /// Note: You can only delete objects that were created by your application.
    /// </remarks>
    /// <param name="healthStore">The HKHealthStore instance</param>
    /// <param name="sample">The HKObject to delete</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if deleted successfully, false otherwise</returns>
    internal static async Task<bool> Delete(
        this HKHealthStore healthStore,
        HKObject sample,
        CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource<bool>();

        healthStore.DeleteObject(sample, (success, error) =>
        {
            if (error is not null)
            {
                tcs.TrySetResult(false);
            }
            else
            {
                tcs.TrySetResult(success);
            }
        });

        using var ct = cancellationToken.Register(() => tcs.TrySetCanceled());
        return await tcs.Task;
    }

    /// <summary>
    /// Reads workout records from HealthKit for a specified time range.
    /// </summary>
    /// <param name="healthStore">The HKHealthStore instance</param>
    /// <param name="timeRange">The time range to query</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Array of HKWorkout records matching the query</returns>
    internal static async Task<HKWorkout[]> ReadWorkouts(
        this HKHealthStore healthStore,
        HealthTimeRange timeRange,
        CancellationToken cancellationToken = default)
    {
        var predicate = HKQuery.GetPredicateForSamples(
            timeRange.StartTime.ToNSDate(),
            timeRange.EndTime.ToNSDate(),
            HKQueryOptions.StrictStartDate
        );

        var tcs = new TaskCompletionSource<HKWorkout[]>();
        var workoutType = HKWorkoutType.WorkoutType;

        var query = new HKSampleQuery(
            workoutType,
            predicate,
            NoLimit,
            [new NSSortDescriptor(HKSample.SortIdentifierStartDate, false)],
            (_, results, error) =>
            {
                if (error is not null)
                {
                    tcs.TrySetResult([]);
                    return;
                }

                var workouts = results?.OfType<HKWorkout>().ToArray() ?? [];
                tcs.TrySetResult(workouts);
            }
        );

        using var ct = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled();
            healthStore.StopQuery(query);
        });

        healthStore.ExecuteQuery(query);
        return await tcs.Task;
    }

    /// <summary>
    /// Deletes all of the objects, or none of them.
    /// </summary>
    internal static async Task<bool> DeleteAll(
        this HKHealthStore healthStore,
        HKObject[] samples,
        CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource<bool>();

        healthStore.DeleteObjects(samples, (success, error) => tcs.TrySetResult(success && error is null));

        using var ct = cancellationToken.Register(() => tcs.TrySetCanceled());
        return await tcs.Task;
    }

    /// <summary>
    /// Reads every sample that matches the predicate.
    /// </summary>
    /// <exception cref="InvalidOperationException">HealthKit could not run the query.</exception>
    internal static async Task<HKSample[]> ReadSamples(
        this HKHealthStore healthStore,
        HKSampleType sampleType,
        NSPredicate predicate,
        CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource<HKSample[]>();

        var query = new HKSampleQuery(
            sampleType,
            predicate,
            NoLimit,
            sortDescriptors: null,
            (_, results, error) =>
            {
                if (error is not null)
                {
                    tcs.TrySetException(new InvalidOperationException(
                        $"HealthKit sample query failed: {error.LocalizedDescription}"));
                    return;
                }

                tcs.TrySetResult(results ?? []);
            });

        using var ct = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled();
            healthStore.StopQuery(query);
        });

        healthStore.ExecuteQuery(query);
        return await tcs.Task;
    }

    /// <summary>
    /// Finds a single sample by its UUID, scoped to the supplied sample type (e.g. a
    /// specific <see cref="HKQuantityType"/>). Returns <c>null</c> when the ID is malformed
    /// or no record matches. Used by the delete and update paths, both of which need an
    /// <see cref="HKObject"/> instance (not a raw predicate) to hand to
    /// <see cref="HKHealthStore.DeleteObject(HKObject, Action{bool, NSError?})"/>.
    /// </summary>
    internal static async Task<HKSample?> FindSampleById(
        this HKHealthStore healthStore,
        HKSampleType sampleType,
        string id,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid))
        {
            return null;
        }

        var uuid = new NSUuid(guid.ToString());
        var predicate = HKQuery.GetPredicateForObject(uuid);

        var tcs = new TaskCompletionSource<HKSample?>();

        var query = new HKSampleQuery(
            sampleType,
            predicate,
            limit: 1,
            sortDescriptors: null,
            (_, results, error) =>
            {
                if (error is not null)
                {
                    tcs.TrySetResult(null);
                    return;
                }

                tcs.TrySetResult(results?.FirstOrDefault());
            });

        using var ct = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled();
            healthStore.StopQuery(query);
        });

        healthStore.ExecuteQuery(query);
        return await tcs.Task;
    }

    /// <summary>
    /// Finds a workout by its UUID.
    /// </summary>
    /// <param name="healthStore">The HKHealthStore instance</param>
    /// <param name="workoutId">The workout UUID string</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The HKWorkout if found, null otherwise</returns>
    internal static async Task<HKWorkout?> FindWorkoutById(
        this HKHealthStore healthStore,
        string workoutId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(workoutId, out var workoutGuid))
        {
            return null;
        }

        var uuid = new NSUuid(workoutGuid.ToString());
        var predicate = HKQuery.GetPredicateForObject(uuid);
        var workoutType = HKWorkoutType.WorkoutType;

        var tcs = new TaskCompletionSource<HKWorkout?>();

        var query = new HKSampleQuery(
            workoutType,
            predicate,
            1,
            null,
            (_, results, error) =>
            {
                if (error is not null)
                {
                    tcs.TrySetResult(null);
                    return;
                }

                var workout = results?.FirstOrDefault() as HKWorkout;
                tcs.TrySetResult(workout);
            }
        );

        using var ct = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled();
            healthStore.StopQuery(query);
        });

        healthStore.ExecuteQuery(query);
        return await tcs.Task;
    }
}
