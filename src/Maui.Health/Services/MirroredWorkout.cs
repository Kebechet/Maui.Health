using Kebechet.Types.Health.Enums;

namespace Maui.Health.Services;

/// <summary>
/// A workout that runs on the Apple Watch and that the iPhone shows. The watch measures and saves it, and it comes to
/// the iPhone's Health app by itself, so do not write it here.
/// </summary>
/// <remarks>
/// HealthKit raises its events on a background thread.
/// </remarks>
public sealed class MirroredWorkout
{
    private readonly IMirroredWorkoutSession _session;
    private bool _isDisconnected;

    internal MirroredWorkout(ActivityType activityType, DateTimeOffset? startTime, WorkoutSessionState state, IMirroredWorkoutSession session)
    {
        ActivityType = activityType;
        StartTime = startTime;
        State = state;
        _session = session;
    }

    /// <summary>
    /// What the user does.
    /// </summary>
    public ActivityType ActivityType { get; }

    /// <summary>
    /// When the workout started on the watch, or null while HealthKit does not tell it.
    /// </summary>
    public DateTimeOffset? StartTime { get; }

    /// <summary>
    /// Whether the workout runs, is paused or has ended.
    /// </summary>
    public WorkoutSessionState State { get; private set; }

    /// <summary>
    /// Whether <see cref="Pause"/>, <see cref="Resume"/> and <see cref="End"/> still reach the watch: false once the
    /// workout has ended or the watch is out of reach.
    /// </summary>
    public bool IsConnected => !_isDisconnected && State != WorkoutSessionState.Ended;

    /// <summary>
    /// The workout was paused, resumed or ended, on the watch or here.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// The watch app sent something: the bytes are what it gave to its session. When iOS had suspended the app, it is
    /// raised once for each thing that the watch sent in the meantime, in their order.
    /// https://developer.apple.com/documentation/healthkit/hkworkoutsession/sendtoremoteworkoutsession(data:completion:)
    /// </summary>
    public event EventHandler<byte[]>? DataReceived;

    /// <summary>
    /// The watch is out of reach. The workout goes on there and the watch tries to connect again: that raises
    /// <see cref="IMirroredWorkoutService.Started"/> with a new <see cref="MirroredWorkout"/>, and this one stays as it is.
    /// </summary>
    public event EventHandler? Disconnected;

    /// <summary>
    /// Pauses the workout on the watch. <see cref="StateChanged"/> tells when it is. Does nothing when it is not
    /// <see cref="IsConnected"/>.
    /// </summary>
    public void Pause()
    {
        if (IsConnected)
        {
            _session.Pause();
        }
    }

    /// <summary>
    /// Goes on with the workout on the watch. <see cref="StateChanged"/> tells when it does. Does nothing when it is not
    /// <see cref="IsConnected"/>.
    /// </summary>
    public void Resume()
    {
        if (IsConnected)
        {
            _session.Resume();
        }
    }

    /// <summary>
    /// Asks the watch to end the workout, which then saves it. Does nothing when it is not <see cref="IsConnected"/>.
    /// </summary>
    public void End()
    {
        if (IsConnected)
        {
            _session.End();
        }
    }

    internal void ChangeState(WorkoutSessionState state)
    {
        if (State == state)
        {
            return;
        }

        State = state;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void ReceiveData(IEnumerable<byte[]> items)
    {
        foreach (var item in items)
        {
            DataReceived?.Invoke(this, item);
        }
    }

    internal void Disconnect()
    {
        if (_isDisconnected)
        {
            return;
        }

        _isDisconnected = true;
        Disconnected?.Invoke(this, EventArgs.Empty);
    }
}
