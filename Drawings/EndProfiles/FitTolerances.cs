using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>Tolerances and limits for comparing end profiles (spec §3.2).</summary>
public sealed record FitTolerances : ExtensibleRecord
{
    /// <summary>Two bolts hold two ends together with enough stability.</summary>
    public const int DefaultMinimumBoltedScrewHoles = 2;

    /// <summary>The default tolerances.</summary>
    public static FitTolerances Default { get; } = new();

    /// <summary>Track positions, gauges and screw holes, mm.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double Joint { get; init; } = 0.5;

    /// <summary>Ground line, mm.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double Landscape { get; init; } = 2.0;

    /// <summary>
    /// Ends whose mandatory joint bolt holes don't all match can still be bolted when at least this many of them line
    /// up, e.g. a low and a high profile of the same family. Optional holes and guide pin holes don't count.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int MinimumBoltedScrewHoles { get; init; } = DefaultMinimumBoltedScrewHoles;
}
