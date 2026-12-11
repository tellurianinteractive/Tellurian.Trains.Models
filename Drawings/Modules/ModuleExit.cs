using System.Text.Json.Serialization;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// An outer module end that can connect to another module (Registry <c>ModuleExit</c>).
/// Its label is unique within the drawing and is text for the reader: on the module it is seldom marked. A layout drawing
/// refers to an exit by its side and number (<see cref="ExitPlace"/>).
/// </summary>
public sealed class ModuleExit : LayoutPart
{
    /// <summary>Free text for the reader, unique within the drawing.</summary>
    public required string Label { get; set; }
    /// <summary>The side of the module the exit is on.</summary>
    public ExitSide Direction { get; set; }

    /// <summary>
    /// The end profile. Each exit has its own, of the module's scale; it may belong to another standard than
    /// the module's, e.g. FREMO at one end and MMM at the other (MD-5). Null for an exit without one: on an internal end
    /// plate (<see cref="ModuleEndPlate.IsInternal"/>), which joins a particular other module, or one whose end profile
    /// isn't known yet. Where such an exit is joined in a layout drawing, the tracks are checked for alignment instead
    /// (<see cref="JointCheck.Alignment"/>). Not written when null.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueReference? EndProfile { get; set; }

    /// <summary>
    /// Whether the end plate is built as drawn or mirrored; a plate can usually be fitted either side out.
    /// Only meaningful for asymmetric end profiles.
    /// </summary>
    public ProfileOrientation Orientation { get; set; }

    /// <summary>
    /// How the module end is wired: two-rail, three-rail, or both for an end wired for both (decision 22 of
    /// <c>CrossAppReview.md</c>). It is data for joining modules only: inside the module it is just tracks. Null in files
    /// written before it, and then it follows from the end profile's tracks (<see cref="EffectiveRailSystems"/>).
    /// </summary>
    public List<RailSystem>? RailSystems { get; set; }

    /// <summary>The exit's end profile, found by <paramref name="lookup"/>; null when the exit has none or it isn't found.</summary>
    public EndProfile? EndProfileFrom(Func<Guid, EndProfile?> lookup)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        return EndProfile is { } reference ? lookup(reference.Id) : null;
    }

    /// <summary>
    /// The rail systems the end is wired for, each once and two-rail first: <see cref="RailSystems"/> when stated, else
    /// those of the tracks of <paramref name="endProfile"/>, its end profile, as files written before
    /// <see cref="RailSystems"/> said it (a three-rail track that two-rail stock can run on is both). Empty when neither
    /// tells.
    /// </summary>
    public IReadOnlyList<RailSystem> EffectiveRailSystems(EndProfile? endProfile)
    {
        if (RailSystems is { Count: > 0 }) return [.. RailSystems.Distinct().Order()];
        if (endProfile is null) return [];
        return [.. endProfile.Tracks.SelectMany(LegacyRailSystems).Distinct().Order()];

        static IEnumerable<RailSystem> LegacyRailSystems(EndProfileTrack track)
        {
            yield return track.RailSystem;
            if (track.RailSystem == RailSystem.ThreeRail && track.IsTwoRailCompatible) yield return RailSystem.TwoRail;
        }
    }

    /// <summary>Rail top relative to the standard's rail-top height, mm; 0 except on ramp modules.</summary>
    public double RailTopOffset { get; set; }

    /// <summary>
    /// The end plate the exit is on (<see cref="ModuleEndPlate.Id"/>); null for an exit with a plate of its own, centred on
    /// it and as wide as its end profile, as in files written before end plates were drawn.
    /// </summary>
    public int? PlateId { get; set; }

    /// <summary>
    /// How far the end profile's centre line is from the centre of its end plate, in end view X (positive towards the
    /// plate's right corner, as seen from outside), mm; 0 when the exit has no plate of its own.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double PlateOffset { get; set; }

    /// <summary>
    /// The centre of the end profile on the joint face, heading out of the module: on an end plate, its
    /// <see cref="ModuleEndPlate.ExitPose(double)"/> at <see cref="PlateOffset"/>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required Pose Pose { get; set; }

    /// <summary>True while a provisionally placed junction exit hasn't been positioned by the user (ModuleDrawing §8.5).</summary>
    public bool IsPositionProvisional { get; set; }

    /// <inheritdoc/>
    public override string ToString() => Label;

    /// <inheritdoc/>
    public override ModuleExit Copy()
    {
        var copy = (ModuleExit)base.Copy();
        copy.RailSystems = RailSystems is null ? null : [.. RailSystems];
        return copy;
    }
}
