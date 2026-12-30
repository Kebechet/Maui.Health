using Kebechet.Types.Health.Enums;

namespace Kebechet.Types.Health.Models.Metrics;

/// <summary>
/// Represents how the user felt, as they told an app. Only iOS 18 and later has it.
/// </summary>
public class StateOfMindDto : HealthMetricBase
{
    /// <summary>
    /// Whether it is about a moment or about the whole day
    /// </summary>
    public required StateOfMindKind Kind { get; init; }

    /// <summary>
    /// From -1, very unpleasant, to 1, very pleasant
    /// </summary>
    public required double Valence { get; init; }

    /// <summary>
    /// The words that the user picked for it
    /// </summary>
    public IReadOnlyList<StateOfMindLabel> Labels { get; init; } = [];

    /// <summary>
    /// What it has to do with
    /// </summary>
    public IReadOnlyList<StateOfMindAssociation> Associations { get; init; } = [];
}
