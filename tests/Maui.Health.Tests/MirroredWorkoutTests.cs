using Kebechet.Types.Health.Enums;
using Maui.Health.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Maui.Health.Tests;

public class MirroredWorkoutTests
{
    private readonly FakeSession _session = new();

    [Fact]
    public void ChangeState_AnotherState_RaisesStateChangedWithTheNewState()
    {
        // Arrange
        var workout = CreateWorkout();
        var states = new List<WorkoutSessionState>();
        void OnStateChanged(object? sender, EventArgs e) => states.Add(((MirroredWorkout)sender!).State);
        workout.StateChanged += OnStateChanged;

        // Act
        workout.ChangeState(WorkoutSessionState.Paused);
        workout.ChangeState(WorkoutSessionState.Paused);
        workout.ChangeState(WorkoutSessionState.Running);
        workout.StateChanged -= OnStateChanged;

        // Assert
        Assert.Equal([WorkoutSessionState.Paused, WorkoutSessionState.Running], states);
    }

    [Fact]
    public void ReceiveData_SeveralItems_RaisesDataReceivedForEachInOrder()
    {
        // Arrange
        var workout = CreateWorkout();
        var received = new List<byte>();
        void OnDataReceived(object? sender, byte[] data) => received.Add(data.Single());
        workout.DataReceived += OnDataReceived;

        // Act
        workout.ReceiveData([[1], [2], [3]]);
        workout.DataReceived -= OnDataReceived;

        // Assert
        Assert.Equal([1, 2, 3], received);
    }

    [Fact]
    public void PauseResumeEnd_Connected_ReachTheSession()
    {
        // Arrange
        var workout = CreateWorkout();

        // Act
        workout.Pause();
        workout.Resume();
        workout.End();

        // Assert
        Assert.Equal(["pause", "resume", "end"], _session.Calls);
    }

    [Fact]
    public void PauseResumeEnd_Disconnected_DoNothing()
    {
        // Arrange
        // HealthKit's session is no longer valid then.
        var workout = CreateWorkout();
        workout.Disconnect();

        // Act
        workout.Pause();
        workout.Resume();
        workout.End();

        // Assert
        Assert.False(workout.IsConnected);
        Assert.Empty(_session.Calls);
    }

    [Fact]
    public void End_AlreadyEnded_DoesNothing()
    {
        // Arrange
        var workout = CreateWorkout();
        workout.ChangeState(WorkoutSessionState.Ended);

        // Act
        workout.End();

        // Assert
        Assert.False(workout.IsConnected);
        Assert.Empty(_session.Calls);
    }

    [Fact]
    public void Disconnect_Twice_RaisesDisconnectedOnceAndKeepsTheState()
    {
        // Arrange
        var workout = CreateWorkout();
        var count = 0;
        void OnDisconnected(object? sender, EventArgs e) => count++;
        workout.Disconnected += OnDisconnected;

        // Act
        workout.Disconnect();
        workout.Disconnect();
        workout.Disconnected -= OnDisconnected;

        // Assert
        Assert.Equal(1, count);
        Assert.Equal(WorkoutSessionState.Running, workout.State);
    }

    [Fact]
    public void Start_Always_RaisesStartedWithTheCurrentWorkout()
    {
        // Arrange
        var service = CreateService();
        var workout = CreateWorkout();
        MirroredWorkout? started = null;
        MirroredWorkout? currentThen = null;
        void OnStarted(object? sender, MirroredWorkout e)
        {
            started = e;
            currentThen = service.Current;
        }
        service.Started += OnStarted;

        // Act
        service.Start(workout);
        service.Started -= OnStarted;

        // Assert
        Assert.Same(workout, started);
        Assert.Same(workout, currentThen);
    }

    [Fact]
    public void Current_WorkoutEnded_IsNull()
    {
        // Arrange
        var service = CreateService();
        var workout = CreateWorkout();
        service.Start(workout);

        // Act
        workout.ChangeState(WorkoutSessionState.Ended);

        // Assert
        Assert.Null(service.Current);
    }

    [Fact]
    public void Current_OldSessionDisconnectsAfterTheNewOneStarted_IsTheNewOne()
    {
        // Arrange
        var service = CreateService();
        var lostWorkout = CreateWorkout();
        var newWorkout = CreateWorkout();
        service.Start(lostWorkout);
        service.Start(newWorkout);

        // Act
        lostWorkout.Disconnect();

        // Assert
        Assert.Same(newWorkout, service.Current);
    }

    private static MirroredWorkoutService CreateService()
    {
        return new MirroredWorkoutService(NullLogger<MirroredWorkoutService>.Instance);
    }

    private MirroredWorkout CreateWorkout()
    {
        return new MirroredWorkout(ActivityType.Running, DateTimeOffset.UtcNow, WorkoutSessionState.Running, _session);
    }

    private sealed class FakeSession : IMirroredWorkoutSession
    {
        public List<string> Calls { get; } = [];

        public void Pause()
        {
            Calls.Add("pause");
        }

        public void Resume()
        {
            Calls.Add("resume");
        }

        public void End()
        {
            Calls.Add("end");
        }
    }
}
