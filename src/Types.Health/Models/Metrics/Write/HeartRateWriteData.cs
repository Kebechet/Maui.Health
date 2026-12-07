namespace Kebechet.Types.Health.Models.Metrics.Write;

/// <summary>
/// Write DTO for one heart rate record, holding one value or many
/// </summary>
public class HeartRateWriteData : IHealthWritable
{
    private readonly IReadOnlyList<HeartRateSample> _samples = [];

    /// <summary>
    /// The values of the record, in any order. An empty list throws: a record without values cannot be stored.
    /// </summary>
    public required IReadOnlyList<HeartRateSample> Samples
    {
        get => _samples;
        init
        {
            if (!value.Any())
            {
                throw new ArgumentException("A heart rate record needs at least one sample.", nameof(Samples));
            }

            _samples = value;
        }
    }

    /// <summary>
    /// Start time of the record: the time of its earliest value
    /// </summary>
    public DateTimeOffset StartTime => Samples.Min(x => x.Timestamp);

    /// <summary>
    /// End time of the record: the time of its latest value
    /// </summary>
    public DateTimeOffset EndTime => Samples.Max(x => x.Timestamp);
}
