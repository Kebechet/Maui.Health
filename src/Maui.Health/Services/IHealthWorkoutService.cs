using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;

namespace Maui.Health.Services;

/// <summary>
/// Interface for workout/activity tracking operations
/// </summary>
public interface IHealthWorkoutService
{
    /// <summary>
    /// Reads workout records from the health data store within the specified time range.
    /// </summary>
    /// <remarks>
    /// Returns a <see cref="WorkoutReadResult"/> so callers can distinguish "platform
    /// returned no workouts" (<see cref="Result.IsSuccess"/> with empty
    /// <see cref="WorkoutReadResult.Workouts"/>) from "platform call failed"
    /// (<see cref="Result.IsError"/> with the exception on
    /// <see cref="Result.ErrorException"/>).
    /// </remarks>
    /// <param name="activityTime">The time range for data retrieval</param>
    Task<WorkoutReadResult> Read(HealthTimeRange activityTime);

    /// <summary>
    /// Writes a completed workout to the health data store.
    /// </summary>
    /// <remarks>
    /// <para>A workout with an <see cref="WorkoutDto.Id"/> is stored once: writing the same one again, as when a watch
    /// delivers it twice, replaces what the app wrote before. Health Connect keeps the record's id then, HealthKit
    /// gives it a new one. A workout with an empty id is a new one each time.</para>
    /// <para><b>Android:</b> <see cref="WorkoutDto.EnergyBurned"/> and <see cref="WorkoutDto.Distance"/> are records of
    /// their own in Health Connect. They are written along when the app may write
    /// <see cref="HealthDataType.ActiveCaloriesBurned"/> and <see cref="HealthDataType.Distance"/>, and left out
    /// otherwise.</para>
    /// <para>It never asks for a permission, so it also works while the app is in the background.</para>
    /// </remarks>
    /// <param name="workout">The workout record to write</param>
    /// <returns>
    /// On success the workout's id in the health store, as the only entry of
    /// <see cref="WriteHealthDataResult.RecordIds"/>. A workout without an <see cref="WorkoutDto.EndTime"/> is
    /// <see cref="Kebechet.Types.Health.Enums.Errors.WriteHealthDataError.DtoConversionFailed"/>.
    /// </returns>
    Task<WriteHealthDataResult> Write(WorkoutDto workout);

    /// <summary>
    /// Deletes a workout record from the health data store
    /// </summary>
    /// <param name="workout">The workout record to delete</param>
    /// <remarks>
    /// Note: You can only delete workout records that were created by your application.
    /// Attempting to delete workouts created by other apps will fail or be ignored by the platform.
    /// On Android the energy and distance that <see cref="Write"/> stored with the workout are deleted too.
    /// </remarks>
    Task Delete(WorkoutDto workout);

    /// <summary>
    /// Gets the currently active workout session, if any
    /// </summary>
    /// <returns>The active WorkoutSession, or null if no session is running</returns>
    Task<WorkoutSession?> GetActive();

    /// <summary>
    /// Checks if a workout session is currently running
    /// </summary>
    /// <returns>True if a session is running, false otherwise</returns>
    Task<bool> IsRunning();

    /// <summary>
    /// Starts a new workout session with the specified activity type.
    /// The session's <see cref="WorkoutSession.DataOrigin"/> is always the running app's stable
    /// bundle identifier (iOS) or package name (Android) — it cannot be supplied by the caller,
    /// because the platform stamps the eventual record with its own source regardless.
    /// </summary>
    /// <param name="activityType">The type of activity being performed</param>
    /// <param name="title">Optional title for the workout</param>
    Task Start(ActivityType activityType, string? title = null);

    /// <summary>
    /// Pauses the currently active workout session
    /// </summary>
    Task Pause();

    /// <summary>
    /// Resumes a paused workout session
    /// </summary>
    Task Resume();

    /// <summary>
    /// Checks if the current workout session is paused
    /// </summary>
    /// <returns>True if the session is paused, false otherwise</returns>
    Task<bool> IsPaused();

    /// <summary>
    /// Ends the active workout session and returns the completed workout DTO.
    /// The caller is responsible for writing the workout to the health store.
    /// </summary>
    /// <returns>The completed WorkoutDto, or null if no active session</returns>
    Task<WorkoutDto?> End();

    /// <summary>
    /// Finds duplicate workout groups from a list of workouts.
    /// Duplicates are identified by: same activity type, different sources, and overlapping times.
    /// </summary>
    /// <param name="workouts">List of workouts to check for duplicates</param>
    /// <param name="dataOrigin">Your app's stable bundle/package identifier. Each returned
    /// <see cref="DuplicateWorkoutGroup"/> uses this value to decide which workout in the group
    /// is <see cref="DuplicateWorkoutGroup.AppWorkout"/> vs.
    /// <see cref="DuplicateWorkoutGroup.ExternalWorkout"/>.</param>
    /// <param name="timeThresholdMinutes">Maximum time difference in minutes to consider as duplicate (default: 5)</param>
    /// <param name="activityType">Optional activity type filter - only find duplicates of this type</param>
    /// <returns>List of duplicate groups, each containing matching workouts</returns>
    List<DuplicateWorkoutGroup> FindDuplicates(
        List<WorkoutDto> workouts,
        string dataOrigin,
        int timeThresholdMinutes = 5,
        ActivityType? activityType = null);
}
