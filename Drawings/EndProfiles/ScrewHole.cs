using System.Text.Json.Serialization;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// A hole in an end plate: for a bolt that joins two module ends (<see cref="ScrewHoleKind.JointBolt"/>, the default)
/// or for a guide pin (<see cref="ScrewHoleKind.GuidePin"/>), and mandatory or only recommended (<see cref="IsOptional"/>).
/// </summary>
public sealed record ScrewHole(Point Center, double Diameter) : ExtensibleRecord
{
    /// <summary>What the hole is for; <see cref="ScrewHoleKind.JointBolt"/> when not written.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ScrewHoleKind Kind { get; init; }

    /// <summary>True for a hole the standard recommends but doesn't require; false when not written.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsOptional { get; init; }

    /// <summary>
    /// Whether the hole can be relied on to bolt two ends together: a mandatory hole for a joint bolt. Optional holes
    /// aren't, since a module may be built without them.
    /// </summary>
    [JsonIgnore]
    public bool IsMandatoryJointBolt => Kind == ScrewHoleKind.JointBolt && !IsOptional;

    /// <summary>The same hole mirrored about the centre line; only for comparing end profiles.</summary>
    public ScrewHole MirroredX() => this with { Center = Center.MirroredX() };

    /// <summary>A guide pin hole where a dowel was drawn, as files up to version 0.9 of the model wrote them.</summary>
    internal static ScrewHole FromDowel(Circle dowel) => new(dowel.Center, dowel.Diameter) { Kind = ScrewHoleKind.GuidePin, ExtensionData = dowel.ExtensionData };
}
