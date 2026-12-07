namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents one heart rate record of a health platform. A record holds one value or many: a watch can store a whole
/// workout, with a value every few seconds, as one record.
/// </summary>
public class HeartRateDto : HealthMetricBase, IHealthTimeRange
{
    /// <summary>
    /// The values of the record, oldest first. To get one flat list from several records, use
    /// <c>records.SelectMany(x => x.Samples)</c>.
    /// </summary>
    public required IReadOnlyList<HeartRateSample> Samples { get; init; }

    /// <summary>
    /// Start time of the record
    /// </summary>
    public required DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// End time of the record. A read returns the records that start in the requested range, so a record can end after it.
    /// </summary>
    public required DateTimeOffset EndTime { get; init; }

    /// <summary>
    /// Unit of measurement (always BPM for heart rate)
    /// </summary>
    public required string Unit { get; init; }
}
