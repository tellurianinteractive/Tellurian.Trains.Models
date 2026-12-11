using System.Text.Json.Serialization;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// An end plate as a part of the drawing (ModuleDrawing §4.2): a straight stretch of the module's outline where it meets
/// other modules. It is drawn before end profiles are given to it, and carries the exits that have one
/// (<see cref="ModuleExit.PlateId"/>), each at an offset along it. The part of an end profile beyond the plate isn't
/// there: it isn't drawn and doesn't count when two ends are checked for fit.
/// </summary>
public sealed class ModuleEndPlate : LayoutPart
{
    /// <summary>The id of the plate, a whole number unique in the drawing.</summary>
    public int Id { get; set; }

    /// <summary>The centre of the plate on its joint face, heading out of the module.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required Pose Pose { get; set; }

    /// <summary>The physical width of the plate, mm.</summary>
    public double Width { get; set; }

    /// <summary>
    /// The plate joins a particular other module, such as the next part of a station built as several modules, without a
    /// standard end profile: its exit has none (<see cref="ModuleExit.EndProfile"/>), and that isn't a problem of the
    /// drawing. Where it is joined in a layout drawing, the tracks are checked for alignment. Written only when true.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsInternal { get; set; }

    /// <summary>
    /// The corner on the left as seen standing outside the module looking at the plate, which is the end view's left:
    /// in plan on the right of the heading.
    /// </summary>
    [JsonIgnore]
    public Point LeftCorner => Pose.Position - Pose.Left * (Width / 2);

    /// <summary>The corner on the right as seen standing outside the module looking at the plate.</summary>
    [JsonIgnore]
    public Point RightCorner => Pose.Position + Pose.Left * (Width / 2);

    /// <summary>
    /// The pose of an exit whose end profile has its centre line <paramref name="offset"/> mm from the centre of the plate,
    /// in end view X (positive towards the right corner, as seen from outside).
    /// </summary>
    public Pose ExitPose(double offset) => Pose with { Position = Pose.Position + Pose.Left * offset };

    /// <inheritdoc/>
    public override ModuleEndPlate Copy() => (ModuleEndPlate)base.Copy();
}
