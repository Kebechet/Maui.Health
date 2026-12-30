namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Marker interface for types that can be written to the health store.
/// Implemented by <see cref="HealthWriteData"/> (point-in-time), <see cref="HealthWriteRangeData"/> (time range),
/// <see cref="Write.HeartRateWriteData"/> (a record of one or more values) and
/// <see cref="Write.WorkoutEffortWriteData"/> (a value for a stored workout).
/// </summary>
public interface IHealthWritable;
