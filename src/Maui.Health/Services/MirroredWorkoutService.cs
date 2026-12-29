using Microsoft.Extensions.Logging;

namespace Maui.Health.Services;

/// <inheritdoc/>
public partial class MirroredWorkoutService : IMirroredWorkoutService
{
    private readonly ILogger<MirroredWorkoutService> _logger;
    private MirroredWorkout? _latest;

    /// <inheritdoc/>
    public MirroredWorkoutService(ILogger<MirroredWorkoutService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc/>
    public partial bool IsSupported { get; }

    /// <inheritdoc/>
    public MirroredWorkout? Current
    {
        get
        {
            var latest = _latest;
            return latest is not null && latest.IsConnected ? latest : null;
        }
    }

    /// <inheritdoc/>
    public event EventHandler<MirroredWorkout>? Started;

    /// <inheritdoc/>
    public partial void Listen();

    internal void Start(MirroredWorkout workout)
    {
        _logger.LogInformation("The watch shares its workout: {ActivityType}", workout.ActivityType);
        _latest = workout;
        Started?.Invoke(this, workout);
    }
}
