using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Enums.Errors;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;

namespace Maui.Health.Services;

public partial class HealthWorkoutService
{
    public partial Task<WorkoutReadResult> Read(HealthTimeRange activityTime)
    {
        try
        {
            return Task.FromResult(new WorkoutReadResult
            {
                ErrorException = new PlatformNotSupportedException("Workout data is not supported on macOS Catalyst."),
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new WorkoutReadResult { ErrorException = ex });
        }
    }

    public partial Task<WorkoutSession?> GetActive()
    {
        try
        {
            return Task.FromResult<WorkoutSession?>(null);
        }
        catch (Exception)
        {
            return Task.FromResult<WorkoutSession?>(null);
        }
    }

    public partial Task<WriteHealthDataResult> Write(WorkoutDto workout)
    {
        return Task.FromResult(new WriteHealthDataResult { Error = WriteHealthDataError.NotSupported });
    }

    public partial Task Delete(WorkoutDto workout)
    {
        try
        {
            return Task.CompletedTask;
        }
        catch (Exception)
        {
            return Task.CompletedTask;
        }
    }

    public partial Task<bool> IsRunning()
    {
        try
        {
            return Task.FromResult(false);
        }
        catch (Exception)
        {
            return Task.FromResult(false);
        }
    }

    public partial Task Start(ActivityType activityType, string? title)
    {
        try
        {
            return Task.CompletedTask;
        }
        catch (Exception)
        {
            return Task.CompletedTask;
        }
    }

    public partial Task Pause()
    {
        try
        {
            return Task.CompletedTask;
        }
        catch (Exception)
        {
            return Task.CompletedTask;
        }
    }

    public partial Task Resume()
    {
        try
        {
            return Task.CompletedTask;
        }
        catch (Exception)
        {
            return Task.CompletedTask;
        }
    }

    public partial Task<bool> IsPaused()
    {
        try
        {
            return Task.FromResult(false);
        }
        catch (Exception)
        {
            return Task.FromResult(false);
        }
    }

    public partial Task<WorkoutDto?> End()
    {
        try
        {
            return Task.FromResult<WorkoutDto?>(null);
        }
        catch (Exception)
        {
            return Task.FromResult<WorkoutDto?>(null);
        }
    }
}
