using System.Globalization;

namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// An exit's end profile drawn beside its end plate in a module's plan view (<see cref="EndProfilePlacement"/>): its end
/// view mapped onto the plan by <see cref="Transform"/>.
/// </summary>
/// <param name="Exit">The exit.</param>
/// <param name="Profile">The end profile as built at the exit (<see cref="EndProfile.Oriented"/>).</param>
/// <param name="Origin">Where the end view's origin (centre line at rail top) is in the plan.</param>
/// <param name="XAxis">The direction in the plan of the end view's X, along the plate.</param>
/// <param name="YAxis">The direction in the plan of the end view's Y (up), towards the plate.</param>
/// <param name="Bounds">The area it takes in the plan.</param>
public sealed record PlacedEndProfile(ModuleExit Exit, EndProfile Profile, Point Origin, Vector XAxis, Vector YAxis, BoundingBox Bounds)
{
    /// <summary>The SVG transform that draws the end view in the plan.</summary>
    public string Transform => string.Create(CultureInfo.InvariantCulture,
        $"matrix({SvgPath.Number(XAxis.X)} {SvgPath.Number(XAxis.Y)} {SvgPath.Number(YAxis.X)} {SvgPath.Number(YAxis.Y)} {SvgPath.Number(Origin.X)} {SvgPath.Number(Origin.Y)})");

    /// <summary>The point in the plan of <paramref name="endView"/>, a point of the end view.</summary>
    public Point ToPlan(Point endView) => Origin + XAxis * endView.X + YAxis * endView.Y;
}

/// <summary>
/// An end plate without an end profile, marked beside it in a module's plan view (<see cref="EndProfilePlacement"/>) by
/// a rectangle as wide as the plate.
/// </summary>
/// <param name="Plate">The end plate.</param>
/// <param name="Corners">The rectangle's corners, in order.</param>
/// <param name="Centre">The rectangle's centre, where its text goes.</param>
/// <param name="TextRotation">The direction of the text: along the plate, read as the end profiles beside plates are.</param>
public sealed record MissingEndProfile(ModuleEndPlate Plate, IReadOnlyList<Point> Corners, Point Centre, Angle TextRotation)
{
    /// <summary>The area it takes in the plan.</summary>
    public BoundingBox Bounds => Corners.Aggregate(BoundingBox.Empty, (box, corner) => box.Including(corner));
}

/// <summary>
/// Where a module's end profiles are drawn beside its end plates in its plan view, so that a drawing can be checked with
/// its end profiles, such as by the module's owner on paper. Each end profile is laid flat outside its plate, a gap away,
/// as seen from outside the module and with its top (rail top) towards the plate: never mirrored, and with its tracks in
/// line with the tracks that end on the plate. A drawn end plate without an end profile gets a rectangle as wide as the
/// plate instead.
/// </summary>
public static class EndProfilePlacement
{
    /// <summary>The distance between an end plate and what is drawn beside it, mm.</summary>
    public const double Gap = 50;

    /// <summary>How deep the rectangle of a missing end profile is, mm: about as deep as an end profile.</summary>
    public const double MissingDepth = 150;

    /// <summary>
    /// The end profiles of <paramref name="drawing"/>'s exits, each beside where it is on its end plate; exits whose end
    /// profiles <paramref name="endProfiles"/> doesn't find are left out.
    /// </summary>
    public static IReadOnlyList<PlacedEndProfile> Placed(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles, double gap = Gap)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        var placed = new List<PlacedEndProfile>();
        foreach (var exit in drawing.Exits.DistinctBy(e => e.Label))
        {
            if (exit.EndProfileFrom(endProfiles) is not { } found) continue;
            var profile = found.Oriented(exit.Orientation);
            var box = EndView(profile);
            var pose = exit.Pose;
            var origin = pose.Position + pose.Forward * (gap + box.Max.Y);
            var xAxis = pose.Left;
            var yAxis = -pose.Forward;
            Point ToPlan(double x, double y) => origin + xAxis * x + yAxis * y;
            var bounds = BoundingBox.Empty
                .Including(ToPlan(box.Min.X, box.Min.Y)).Including(ToPlan(box.Max.X, box.Min.Y))
                .Including(ToPlan(box.Max.X, box.Max.Y)).Including(ToPlan(box.Min.X, box.Max.Y));
            placed.Add(new(exit, profile, origin, xAxis, yAxis, bounds));
        }
        return placed;
    }

    /// <summary>The drawn end plates of <paramref name="drawing"/> without an end profile (<see cref="ModuleDrawing.PlatesWithoutEndProfile"/>), each marked beside it.</summary>
    public static IReadOnlyList<MissingEndProfile> Missing(ModuleDrawing drawing, double gap = Gap, double depth = MissingDepth)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return [.. drawing.PlatesWithoutEndProfile().Select(plate =>
        {
            var pose = plate.Pose;
            var half = pose.Left * (plate.Width / 2);
            var near = pose.Position + pose.Forward * gap;
            var far = near + pose.Forward * depth;
            return new MissingEndProfile(plate, [near - half, near + half, far + half, far - half], near + pose.Forward * (depth / 2), pose.Heading + Angle.Quarter);
        })];
    }

    /// <summary>What an end profile's end view takes: its outline, ground line, tracks and holes, and rail top.</summary>
    private static BoundingBox EndView(EndProfile profile)
    {
        var box = BoundingBox.Empty.Including(Point.Origin);
        if (profile.Outline is { } outline) box = box.Union(outline.ToPath().Bounds);
        if (profile.GroundLine is { } ground) box = box.Union(ground.ToPath().Bounds);
        foreach (var track in profile.Tracks) box = box.Union(profile.TrackBounds(track));
        foreach (var hole in profile.ScrewHoles) box = box.Including(hole.Center);
        return box;
    }
}
