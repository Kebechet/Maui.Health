using Maui.Health.Platforms.Android.Helpers;
using Xunit;

namespace Maui.Health.Tests;

public class WorkoutRecordIdsTests
{
    [Fact]
    public void RecordIds_OfTheSameWorkout_StayTheSame()
    {
        // Arrange
        // An id that the app wrote with once has to be found again by every later version, so it must not change.
        const string workoutId = "a1";

        // Act
        var energyId = WorkoutRecordIds.GetEnergyRecordId(workoutId);
        var distanceId = WorkoutRecordIds.GetDistanceRecordId(workoutId);

        // Assert
        Assert.Equal("a1:energy", energyId);
        Assert.Equal("a1:distance", distanceId);
    }
}
