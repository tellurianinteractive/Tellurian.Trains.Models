using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The main path of a module: the centre line from its first end plate to the second, which its measures are taken along. A
/// drawing without one, such as a converted CAD drawing, still shows it when its end plates allow only one simple shape.
/// </summary>
public static class ModuleMainPath
{
    /// <summary>Two end plates face each other, and two parts of a path continue each other, when they are this close to straight, degrees.</summary>
    public const double StraightAngle = 0.5;

    /// <summary>How far the end plates, or a track along the path, may be from where the shape would put them, mm.</summary>
    public const double Mismatch = 3;

    /// <summary>The most a path turns between two end plates, degrees: more, and its curve can't be told.</summary>
    public const double MaxTurn = 170;

    /// <summary>
    /// The drawing's main path, or else the one its two end plates show: a straight, a curve of one radius, or both when the
    /// drawn tracks follow it. Null when there is none or the shape can't be told for sure.
    /// </summary>
    public static SegmentPath? Of(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        if (drawing.MainPath?.ToPath() is { } drawn) return drawn;
        var plates = PlatePoses(drawing);
        return Find(plates) ?? FindStraightAndCurve(plates, ModuleTrackPath.AlongTracks(drawing));
    }

    /// <summary>
    /// The main path between two end plates, given by their poses heading out of the module: plates facing each other in line
    /// give a straight, and plates at an angle, equally far from the corner a curve between them turns round, give one curve.
    /// Null for every other shape.
    /// </summary>
    public static SegmentPath? Find(IReadOnlyList<Pose> plates)
    {
        ArgumentNullException.ThrowIfNull(plates);
        if (plates.Count != 2) return null;
        var start = plates[0].Reversed();
        var end = plates[1];
        if (Math.Abs(Turn(start, end)) <= StraightAngle)
        {
            var chord = end.Position - start.Position;
            var along = start.Forward.Dot(chord);
            return Math.Abs(start.Forward.Cross(chord)) > Mismatch || along <= 0 ? null : new PathBuilder(start).Straight(along).Build();
        }
        if (Corner(start, end) is not var (toCorner, fromCorner) || Math.Abs(toCorner - fromCorner) > Mismatch) return null;
        return new PathBuilder(start).Curve(Radius((toCorner + fromCorner) / 2, Turn(start, end)), Turn(start, end)).Build();
    }

    /// <summary>
    /// A straight followed by a curve, or a curve followed by a straight. The plates alone don't tell it from a tighter curve
    /// between two straights, so the drawn tracks must follow it: at the same distance beside it all the way.
    /// </summary>
    private static SegmentPath? FindStraightAndCurve(IReadOnlyList<Pose> plates, SegmentPath? tracks)
    {
        if (plates.Count != 2 || tracks is null) return null;
        var start = plates[0].Reversed();
        var end = plates[1];
        if (Corner(start, end) is not var (toCorner, fromCorner)) return null;
        var turn = Turn(start, end);
        var radius = Radius(Math.Min(toCorner, fromCorner), turn);
        var straight = Math.Abs(toCorner - fromCorner);
        var builder = new PathBuilder(start);
        var path = toCorner > fromCorner ? builder.Straight(straight).Curve(radius, turn).Build() : builder.Curve(radius, turn).Straight(straight).Build();
        var offsets = tracks.Tessellate().Points.Select(p => path.Project(p).Offset).ToList();
        return offsets.Max() - offsets.Min() <= Mismatch ? path : null;
    }

    /// <summary>The poses of the end plates: the drawn ones, and those of the exits that have a plate of their own.</summary>
    internal static IReadOnlyList<Pose> PlatePoses(ModuleDrawing drawing) =>
        [.. drawing.EndPlates.Select(p => p.Pose), .. drawing.Exits.Where(e => e.PlateId is not { } id || drawing.EndPlate(id) is null).Select(e => e.Pose)];

    private static double Turn(Pose start, Pose end) => (end.Heading - start.Heading).Signed.Degrees;

    private static double Radius(double toCorner, double turn) => toCorner / Math.Tan(Math.Abs(turn) / 2 * Math.PI / 180);

    /// <summary>How far the plates are from the corner a curve between them turns round; null when there is no such corner between them.</summary>
    private static (double ToCorner, double FromCorner)? Corner(Pose start, Pose end)
    {
        if (Math.Abs(Turn(start, end)) is <= StraightAngle or > MaxTurn) return null;
        // start + toCorner·forward(start) = end − fromCorner·forward(end).
        var chord = end.Position - start.Position;
        var sine = start.Forward.Cross(end.Forward);
        var toCorner = chord.Cross(end.Forward) / sine;
        var fromCorner = start.Forward.Cross(chord) / sine;
        return toCorner > 0 && fromCorner > 0 ? (toCorner, fromCorner) : null;
    }
}
