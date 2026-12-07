namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Marker interface for types that can be written to the health store.
/// Implemented by <see cref="HealthWriteData"/> (point-in-time), <see cref="HealthWriteRangeData"/> (time range) and
/// <see cref="Write.HeartRateWriteData"/> (a record of one or more values).
/// </summary>
public interface IHealthWritable;
