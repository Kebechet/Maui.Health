using System.Runtime.Versioning;
using Foundation;
using HealthKit;
using Kebechet.Types.Health.Enums;
using Maui.Health.Platforms.iOS.Extensions;
using Maui.Health.Services;
using Microsoft.Extensions.Logging;

namespace Maui.Health.Platforms.iOS;

/// <summary>
/// Passes on what HealthKit tells about the watch's session, and what the app asks of it.
/// </summary>
[SupportedOSPlatform("ios17.0")]
internal sealed class MirroredWorkoutSession : HKWorkoutSessionDelegate, IMirroredWorkoutSession
{
    private readonly HKWorkoutSession _session;
    private readonly MirroredWorkout _workout;
    private readonly ILogger _logger;

    private MirroredWorkoutSession(HKWorkoutSession session, ILogger logger)
    {
        _session = session;
        _logger = logger;
        _workout = new MirroredWorkout(
            session.WorkoutConfiguration.ActivityType.ToActivityType(),
            session.StartDate?.ToDateTimeOffset(),
            ToState(session.State),
            this);
    }

    internal static MirroredWorkout Open(HKWorkoutSession session, ILogger logger)
    {
        var mirroredSession = new MirroredWorkoutSession(session, logger);
        session.Delegate = mirroredSession;

        return mirroredSession._workout;
    }

    public void Pause()
    {
        _session.Pause();
    }

    public void Resume()
    {
        _session.Resume();
    }

    /// <summary>
    /// Stops the session instead of ending it, so that the watch app can save the workout and then end it.
    /// https://developer.apple.com/documentation/healthkit/hkworkoutsession/stopactivity(with:)
    /// </summary>
    public void End()
    {
        _session.StopActivity(NSDate.Now);
    }

    public override void DidChangeToState(HKWorkoutSession workoutSession, HKWorkoutSessionState toState, HKWorkoutSessionState fromState, NSDate date)
    {
        _workout.ChangeState(ToState(toState));
    }

    // HealthKit tells the end of a failed session on its own, as a new state.
    public override void DidFail(HKWorkoutSession workoutSession, NSError error)
    {
        _logger.LogWarning("The watch's workout failed: {Error}", error.LocalizedDescription);
    }

    public override void DidReceiveData(HKWorkoutSession workoutSession, NSData[] data)
    {
        _workout.ReceiveData(data.Select(x => x.ToArray()));
    }

    public override void DidDisconnect(HKWorkoutSession workoutSession, NSError? error)
    {
        _logger.LogInformation("The watch's workout is no longer connected: {Error}", error?.LocalizedDescription);
        _workout.Disconnect();
    }

    private static WorkoutSessionState ToState(HKWorkoutSessionState state)
    {
        return state switch
        {
#pragma warning disable CA1416 // The binding leaves Mac Catalyst out of the platforms of Paused and Stopped; this file is only built for iOS.
            HKWorkoutSessionState.Paused => WorkoutSessionState.Paused,
            HKWorkoutSessionState.Stopped or HKWorkoutSessionState.Ended => WorkoutSessionState.Ended,
#pragma warning restore CA1416
            _ => WorkoutSessionState.Running
        };
    }
}
